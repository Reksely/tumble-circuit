# Supabase auth — shared contract

Branch `game/auth-supabase`, based on `6f29868`. Three sections are built against this contract:
**A backend**, **B client UI/session**, **C native provider flows**. Nothing outside a section's
file list may be edited; if a section needs a change here, it stops and says so.

## Principles that are not negotiable

- **No auto guest.** First launch shows the welcome screen. Nothing creates or signs into a player
  without an explicit provider sign-in. A failed or cancelled sign-in returns to welcome; it never
  falls back to a guest.
- **Account ownership comes only from trusted Supabase identity data.** Never from a client-supplied
  email, name, or `user_metadata`. Email is never used to match an account.
- **No privileged key in Unity.** The client gets only the project URL and the publishable key.
  `TC_SUPABASE_SECRET_KEY` is backend-only and optional.
- **The Supabase session is exchanged, not stored.** After a successful provider sign-in the client
  trades the Supabase access token for the game's own session and keeps only the existing game
  refresh token (`DeviceCredentials`). No Supabase refresh token is ever persisted, so there is no
  new secret at rest on the device.

## Configuration

| Env | Where | Required | Purpose |
|---|---|---|---|
| `TC_SUPABASE_URL` | backend + client | yes | `https://<ref>.supabase.co` |
| `TC_SUPABASE_PUBLISHABLE_KEY` | backend + client | yes | `apikey` header; client-safe |
| `TC_SUPABASE_SECRET_KEY` | backend only | no | admin user deletion only |

Unset URL/key means auth is **unconfigured**: the client shows welcome with the provider buttons
disabled and an explicit "sign-in is not configured yet" message. It never signs anyone in.

## Backend (section A)

### Token verification
Verify the Supabase access token with `jose` `createRemoteJWKSet` against
`${TC_SUPABASE_URL}/auth/v1/.well-known/jwks.json`, issuer `${TC_SUPABASE_URL}/auth/v1`,
`requiredClaims: ['sub','exp','iat']`, and a short `maxTokenAge`. Never accept a key URL from a
token. Verification failure is always `401 SUPABASE_AUTH_FAILED` with no detail.

### Trusted identity lookup
The provider subject is **not** in the JWT. To learn it, the backend calls
`GET ${TC_SUPABASE_URL}/auth/v1/user` with the user's bearer token and the `apikey` header, and
reads `identities[]` -> `{provider, identity_data.sub}`. That response comes from Supabase to our
server, so it is trusted; the client never supplies it. Only called when the fast path misses.

### Schema (migration `018_supabase_identities.sql`)
```sql
CREATE TABLE supabase_identities (
  supabase_user_id uuid PRIMARY KEY,
  player_id uuid NOT NULL UNIQUE REFERENCES players(id) ON DELETE CASCADE,
  created_at timestamptz NOT NULL DEFAULT now()
);
CREATE TABLE provider_identities (
  provider text NOT NULL CHECK (provider IN ('apple','google')),
  subject  text NOT NULL CHECK (length(subject) BETWEEN 1 AND 255),
  player_id uuid NOT NULL REFERENCES players(id) ON DELETE CASCADE,
  PRIMARY KEY (provider, subject)
);
-- One account per provider per player.
CREATE UNIQUE INDEX provider_identities_one_per_provider ON provider_identities(player_id, provider);
-- Adopt everyone who already linked Apple through the native bridge. Apple's subject is stable
-- for our team, so the same person arriving through Supabase resolves to their existing player.
INSERT INTO provider_identities(provider,subject,player_id)
  SELECT 'apple',subject,player_id FROM apple_accounts ON CONFLICT DO NOTHING;
-- Everyone who exists today has already chosen a name.
ALTER TABLE players ADD COLUMN onboarded boolean NOT NULL DEFAULT true;
```

### Resolution order (one transaction, advisory lock on the Supabase user id)
1. `supabase_identities` hit -> that player. No network call.
2. Else, trusted identities from `/auth/v1/user`; for each `(provider, subject)` look up
   `provider_identities` -> adopt that player and record the Supabase mapping.
3. Else, if the caller presented a valid game bearer for a player with no provider identity, link
   that player (the guest-upgrade path), preserving inventory, bolts, XP and rewards.
4. Else, create a new player with `onboarded=false`.

Concurrency: the advisory lock plus the unique constraints make this idempotent. Two simultaneous
sign-ins converge on one player; a second player can never be created for the same Supabase user;
one player can never hold two accounts of the same provider; `409 ACCOUNT_ALREADY_LINKED` when a
link would take a player that already has that provider.

### Endpoints
| Method | Path | Body | Returns |
|---|---|---|---|
| POST | `/v1/auth/supabase` | `{accessToken, link?: boolean}` | `{playerId, accessToken, refreshToken, expiresIn, provider, needsNickname, adopted}` |
| POST | `/v1/auth/nickname` | `{name}` | `{name}` — once; `409 ALREADY_ONBOARDED` after |
| GET | `/v1/account` | – | `{provider, providers[], needsNickname, identityDeletionAvailable}` |
| DELETE | `/v1/account` | `{confirm:"DELETE"}` | `{gameDataDeleted, identityRevoked, identityDeleted}` |
| POST | `/v1/auth/logout` | – | unchanged; also revokes the Supabase session when possible |

`link` is only honoured with a valid game bearer. Rate-limit `/v1/auth/supabase` like the other
auth routes.

### Deletion semantics — must be honest
1. Revoke the Supabase session: `POST ${TC_SUPABASE_URL}/auth/v1/logout?scope=global` with the
   user's token. Tokens already issued stay valid until expiry, so this is done first.
2. Delete the game player row and everything cascading from it -> `gameDataDeleted: true`.
3. If `TC_SUPABASE_SECRET_KEY` is set, `DELETE ${TC_SUPABASE_URL}/auth/v1/admin/users/{uid}` ->
   `identityDeleted: true`. If it is not set, `identityDeleted: false`.

The UI must reflect `identityDeleted` truthfully. **Never describe deletion as complete when only
the game row was removed** — the provider link and email still exist in Supabase in that case.

## Client provider flows (section C)

```csharp
public enum SupabaseProvider { Apple, Google }
public static class SupabaseAuth
{
    public static bool Configured { get; }          // URL + publishable key present
    public static bool Available(SupabaseProvider p);// Apple: iOS only. Google: all platforms.
    // Returns a Supabase ACCESS TOKEN, or throws SupabaseAuthException.
    // Cancellation by the user throws OperationCanceledException, never a generic failure.
    public static Task<string> SignIn(SupabaseProvider p, CancellationToken ct);
}
public sealed class SupabaseAuthException : Exception { public string Code { get; } }
```

- **Google, every platform**: OAuth 2.0 **PKCE**, `code_challenge_method=S256`, cryptographically
  random `code_verifier` and `state`; the system browser only — **never an embedded webview**.
  - macOS: loopback listener on an **ephemeral** port, redirect `http://127.0.0.1:<port>/auth/callback`.
  - iOS: `ASWebAuthenticationSession` with the exact scheme `com.courierclub.tumblecircuit://auth-callback`.
  - The `state` must match on return or the attempt fails; the verifier is single-use; the listener
    times out and is always torn down.
- **Apple, iOS only**: the existing native bridge. Generate a raw nonce, send **SHA-256(nonce)** to
  Apple and the **raw** nonce to Supabase `POST /auth/v1/token?grant_type=id_token`.
- On Mac, `Available(Apple)` is false and the button is not shown at all.

## Client UI and session (section B)

- A welcome screen shown before the lobby and before any online action, with Continue with Apple
  (iOS only) and Continue with Google. Cute and concise, existing palette and helpers.
- After a first sign-in where `needsNickname` is true, an explicit nickname step before the lobby.
- A restorable game session skips welcome entirely and goes straight to the lobby.
- Cancellation or error stays on welcome with a retry and a plain message. No guest fallback.
- An existing saved guest is offered a link that keeps its progress; declining leaves it alone.
- Logout, account switching, and deletion are reachable from Settings -> account, and deletion must
  state truthfully what was removed.
