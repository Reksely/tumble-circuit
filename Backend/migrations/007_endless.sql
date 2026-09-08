ALTER TABLE lobbies DROP CONSTRAINT lobbies_mode_check;
ALTER TABLE lobbies ADD CONSTRAINT lobbies_mode_check CHECK (mode IN ('knockout','grand_prix','teams','endless'));
