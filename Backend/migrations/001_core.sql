CREATE TABLE players (
 id uuid PRIMARY KEY, name varchar(20) NOT NULL,
 bolts integer NOT NULL DEFAULT 0 CHECK (bolts >= 0), xp integer NOT NULL DEFAULT 0 CHECK (xp >= 0),
 wins integer NOT NULL DEFAULT 0, matches integer NOT NULL DEFAULT 0,
 created_at timestamptz NOT NULL DEFAULT now()
);
CREATE TABLE sessions (
 id uuid PRIMARY KEY, player_id uuid NOT NULL REFERENCES players ON DELETE CASCADE,
 refresh_hash char(64) NOT NULL UNIQUE, expires_at timestamptz NOT NULL,
 revoked boolean NOT NULL DEFAULT false
);
CREATE TABLE cosmetics (
 id varchar(40) PRIMARY KEY, name varchar(60) NOT NULL,
 slot varchar(16) NOT NULL CHECK (slot IN ('paint','head','back','trail','emote')),
 asset_key varchar(80) NOT NULL, rarity varchar(16) NOT NULL,
 price integer NOT NULL CHECK (price >= 0), available boolean NOT NULL DEFAULT true
);
CREATE TABLE inventory (
 player_id uuid NOT NULL REFERENCES players ON DELETE CASCADE,
 cosmetic_id varchar(40) NOT NULL REFERENCES cosmetics,
 granted_at timestamptz NOT NULL DEFAULT now(), PRIMARY KEY (player_id, cosmetic_id)
);
CREATE TABLE equipment (
 player_id uuid NOT NULL REFERENCES players ON DELETE CASCADE, slot varchar(16) NOT NULL,
 cosmetic_id varchar(40) NOT NULL,
 PRIMARY KEY (player_id, slot), FOREIGN KEY (player_id,cosmetic_id) REFERENCES inventory
);
CREATE TABLE wallet_ledger (
 id uuid PRIMARY KEY, player_id uuid NOT NULL REFERENCES players ON DELETE CASCADE,
 reason varchar(120) NOT NULL, bolts integer NOT NULL, xp integer NOT NULL DEFAULT 0,
 created_at timestamptz NOT NULL DEFAULT now(), UNIQUE (player_id,reason)
);
CREATE TABLE lobbies (
 id uuid PRIMARY KEY, code char(6) NOT NULL UNIQUE, host_id uuid NOT NULL REFERENCES players,
 visibility varchar(8) NOT NULL CHECK (visibility IN ('private','public')),
 mode varchar(16) NOT NULL CHECK (mode IN ('knockout','grand_prix','teams')),
 max_players integer NOT NULL CHECK (max_players BETWEEN 2 AND 32),
 playlist jsonb NOT NULL, bot_fill boolean NOT NULL DEFAULT true, abilities boolean NOT NULL DEFAULT true,
 state varchar(16) NOT NULL DEFAULT 'waiting' CHECK (state IN ('waiting','allocating','playing','finished','closed')),
 revision integer NOT NULL DEFAULT 1, created_at timestamptz NOT NULL DEFAULT now(),
 updated_at timestamptz NOT NULL DEFAULT now()
);
CREATE TABLE lobby_members (
 player_id uuid PRIMARY KEY REFERENCES players ON DELETE CASCADE,
 lobby_id uuid NOT NULL REFERENCES lobbies ON DELETE CASCADE,
 ready boolean NOT NULL DEFAULT false, joined_at timestamptz NOT NULL DEFAULT now(),
 last_seen timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX lobby_members_room ON lobby_members(lobby_id);
CREATE TABLE matches (
 id uuid PRIMARY KEY, lobby_id uuid NOT NULL REFERENCES lobbies,
 state varchar(16) NOT NULL CHECK (state IN ('allocating','playing','finished','cancelled')),
 server_id varchar(80), endpoint varchar(240), result_hash char(64),
 created_at timestamptz NOT NULL DEFAULT now(), started_at timestamptz, finished_at timestamptz
);
CREATE UNIQUE INDEX one_live_match_per_lobby ON matches(lobby_id) WHERE state IN ('allocating','playing');
CREATE TABLE match_players (
 match_id uuid NOT NULL REFERENCES matches, player_id uuid NOT NULL REFERENCES players,
 place integer, finished boolean, PRIMARY KEY (match_id,player_id)
);
CREATE TABLE events (
 id varchar(40) PRIMARY KEY, title varchar(80) NOT NULL, description varchar(300) NOT NULL,
 starts_at timestamptz NOT NULL, ends_at timestamptz NOT NULL CHECK (ends_at > starts_at),
 metric varchar(16) NOT NULL CHECK (metric IN ('matches','finishes','wins')),
 target integer NOT NULL CHECK (target BETWEEN 1 AND 1000),
 reward_bolts integer NOT NULL CHECK (reward_bolts BETWEEN 0 AND 10000),
 reward_cosmetic varchar(40) REFERENCES cosmetics, playlist jsonb NOT NULL
);
CREATE TABLE event_progress (
 player_id uuid NOT NULL REFERENCES players ON DELETE CASCADE, event_id varchar(40) NOT NULL REFERENCES events,
 progress integer NOT NULL DEFAULT 0, claimed_at timestamptz,
 PRIMARY KEY (player_id,event_id)
);
INSERT INTO cosmetics(id,name,slot,asset_key,rarity,price) VALUES
 ('paint_tangerine','Tangerine','paint','paint/0','standard',0),
 ('paint_seaglass','Sea Glass','paint','paint/1','standard',150),
 ('paint_lilac','Lilac','paint','paint/2','standard',150),
 ('paint_solar','Solar','paint','paint/3','standard',150),
 ('paint_bubblegum','Bubblegum','paint','paint/4','standard',150),
 ('paint_moondust','Moon Dust','paint','paint/5','standard',150);
