-- Preserve existing ownership and equipment IDs while applying the owner's new art direction.
UPDATE cosmetics SET name='Petal Ears' WHERE id='head_none';
UPDATE cosmetics SET name='Cloud Satchel' WHERE id='back_none';
UPDATE cosmetics SET name='Picnic Captain' WHERE id='head_captain';
UPDATE cosmetics SET name='Dewdrop Crown' WHERE id='head_crown';
UPDATE cosmetics SET name='Bubble Beats' WHERE id='head_orbit';
