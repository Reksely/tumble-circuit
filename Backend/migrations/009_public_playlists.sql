ALTER TABLE lobbies ADD COLUMN queue_key varchar(80);
UPDATE lobbies SET queue_key=mode WHERE visibility='public';
CREATE INDEX lobbies_public_queue ON lobbies(queue_key,created_at) WHERE visibility='public' AND state='waiting';
