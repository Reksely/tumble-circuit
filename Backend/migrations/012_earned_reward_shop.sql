-- A whole-look reward for Bolts earned from matches, missions and the free pass.
-- There is no real-money currency purchase flow. Existing ownership is preserved.
UPDATE cosmetics SET price=600,unlock_metric=NULL,unlock_target=0 WHERE id='skin_mintpost';
