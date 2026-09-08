CREATE TABLE social_profiles (
  player_id uuid PRIMARY KEY REFERENCES players(id) ON DELETE CASCADE,
  friend_code varchar(12) NOT NULL UNIQUE,
  last_seen timestamptz
);
CREATE TABLE friendships (
  low_id uuid NOT NULL REFERENCES players(id) ON DELETE CASCADE,
  high_id uuid NOT NULL REFERENCES players(id) ON DELETE CASCADE,
  requested_by uuid NOT NULL REFERENCES players(id) ON DELETE CASCADE,
  accepted boolean NOT NULL DEFAULT false,
  created_at timestamptz NOT NULL DEFAULT now(),
  PRIMARY KEY(low_id,high_id),
  CHECK(low_id < high_id),
  CHECK(requested_by=low_id OR requested_by=high_id)
);
CREATE INDEX friendships_high ON friendships(high_id);
CREATE TABLE player_blocks (
  blocker_id uuid NOT NULL REFERENCES players(id) ON DELETE CASCADE,
  blocked_id uuid NOT NULL REFERENCES players(id) ON DELETE CASCADE,
  PRIMARY KEY(blocker_id,blocked_id), CHECK(blocker_id<>blocked_id)
);
CREATE INDEX blocks_recipient ON player_blocks(blocked_id);
CREATE TABLE party_invites (
  id uuid PRIMARY KEY,
  sender_id uuid NOT NULL REFERENCES players(id) ON DELETE CASCADE,
  recipient_id uuid NOT NULL REFERENCES players(id) ON DELETE CASCADE,
  lobby_id uuid NOT NULL REFERENCES lobbies(id) ON DELETE CASCADE,
  created_at timestamptz NOT NULL DEFAULT now(),
  expires_at timestamptz NOT NULL DEFAULT now()+interval '5 minutes',
  UNIQUE(sender_id,recipient_id,lobby_id), CHECK(sender_id<>recipient_id)
);
CREATE INDEX invites_recipient ON party_invites(recipient_id,expires_at);
CREATE INDEX invites_sender ON party_invites(sender_id,expires_at);
