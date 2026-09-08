-- Add a character silhouette slot independently of paint and wearable ownership.
ALTER TABLE cosmetics DROP CONSTRAINT cosmetics_slot_check;
ALTER TABLE cosmetics ADD CONSTRAINT cosmetics_slot_check
 CHECK (slot IN ('body','paint','head','back','trail','emote'));
INSERT INTO cosmetics(id,name,slot,asset_key,rarity,price) VALUES
 ('body_cloud','Cloud','body','CourierBuddy','standard',0),
 ('body_mallow','Mallow','body','CourierMallowRound','standard',0);
INSERT INTO inventory(player_id,cosmetic_id)
 SELECT p.id,c.id FROM players p CROSS JOIN cosmetics c WHERE c.id IN ('body_cloud','body_mallow')
 ON CONFLICT DO NOTHING;
INSERT INTO equipment(player_id,slot,cosmetic_id)
 SELECT id,'body','body_cloud' FROM players ON CONFLICT DO NOTHING;
