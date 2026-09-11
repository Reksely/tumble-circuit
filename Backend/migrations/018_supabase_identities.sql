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
