-- Version 1 collection: whole characters earned through verified play.
-- Existing inventory and equipment remain intact for beta-client compatibility.
ALTER TABLE cosmetics ADD COLUMN unlock_metric varchar(16)
 CHECK (unlock_metric IN ('matches','wins','xp'));
ALTER TABLE cosmetics ADD COLUMN unlock_target integer NOT NULL DEFAULT 0 CHECK (unlock_target>=0);
INSERT INTO cosmetics(id,name,slot,asset_key,rarity,price,unlock_metric,unlock_target) VALUES
 ('skin_picnic','Picnic Captain','body','skin/picnic','rare',0,'matches',3),
 ('skin_bubble','Bubble Beats','body','skin/bubble','rare',0,'xp',450),
 ('skin_petaldream','Petal Dream','body','skin/petaldream','rare',0,'xp',900),
 ('skin_mintpost','Mint Post','body','skin/mintpost','rare',0,'matches',12),
 ('skin_star','Star Courier','body','skin/star','epic',0,'xp',1350),
 ('skin_dewdrop','Dewdrop Royal','body','skin/dewdrop','epic',0,'xp',1800);
-- Honour looks already earned in previous beta builds.
INSERT INTO inventory(player_id,cosmetic_id)
 SELECT i.player_id, mapping.skin FROM inventory i JOIN (VALUES
 ('head_captain','skin_picnic'),('head_orbit','skin_bubble'),('paint_lilac','skin_petaldream'),
 ('back_parcel','skin_mintpost'),('back_jets','skin_star'),('head_crown','skin_dewdrop')) AS mapping(old_id,skin)
 ON i.cosmetic_id=mapping.old_id ON CONFLICT DO NOTHING;
