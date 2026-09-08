-- The round character has no built-in ears or backpack. Preserve ownership IDs.
UPDATE cosmetics SET name='No headwear' WHERE id='head_none';
UPDATE cosmetics SET name='No backpack' WHERE id='back_none';
