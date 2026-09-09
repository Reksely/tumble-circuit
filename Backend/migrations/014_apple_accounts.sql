CREATE TABLE apple_accounts (
  subject text PRIMARY KEY CHECK (length(subject) BETWEEN 1 AND 255),
  player_id uuid NOT NULL UNIQUE REFERENCES players(id) ON DELETE CASCADE,
  created_at timestamptz NOT NULL DEFAULT now()
);
CREATE TABLE apple_auth_challenges (
  id uuid PRIMARY KEY,
  nonce_hash text NOT NULL,
  player_id uuid REFERENCES players(id) ON DELETE CASCADE,
  expires_at timestamptz NOT NULL
);
CREATE INDEX apple_auth_challenges_expiry ON apple_auth_challenges(expires_at);
