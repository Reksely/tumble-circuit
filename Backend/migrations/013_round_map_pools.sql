ALTER TABLE lobbies ADD COLUMN map_pools jsonb NOT NULL DEFAULT '[]'::jsonb;
