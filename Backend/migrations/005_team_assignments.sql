ALTER TABLE lobbies ADD COLUMN team_count integer NOT NULL DEFAULT 2 CHECK (team_count BETWEEN 2 AND 6);
ALTER TABLE lobby_members ADD COLUMN team_id integer NOT NULL DEFAULT 0 CHECK (team_id BETWEEN 0 AND 5);
ALTER TABLE match_players ADD COLUMN team_id integer NOT NULL DEFAULT 0 CHECK (team_id BETWEEN 0 AND 5);
