CREATE TABLE clans (
 id uuid PRIMARY KEY, code varchar(8) NOT NULL UNIQUE,
 name varchar(24) NOT NULL CHECK(length(name)>=3), emblem smallint NOT NULL CHECK(emblem BETWEEN 0 AND 5),
 leader_id uuid NOT NULL REFERENCES players(id), lobby_id uuid REFERENCES lobbies(id) ON DELETE SET NULL,
 created_at timestamptz NOT NULL DEFAULT now()
);
CREATE TABLE clan_members (
 player_id uuid PRIMARY KEY REFERENCES players(id) ON DELETE CASCADE,
 clan_id uuid NOT NULL REFERENCES clans(id) ON DELETE CASCADE,
 joined_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX clan_members_clan ON clan_members(clan_id);
