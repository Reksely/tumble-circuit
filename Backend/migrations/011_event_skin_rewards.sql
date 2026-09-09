UPDATE events e SET reward_cosmetic=mapping.skin FROM (VALUES
 ('paint_solar','skin_star'),('paint_seaglass','skin_mintpost'),('paint_bubblegum','skin_petaldream'),
 ('paint_moondust','skin_dewdrop'),('paint_tangerine','skin_picnic'),('head_captain','skin_picnic'),('head_orbit','skin_bubble'),('paint_lilac','skin_petaldream'),
 ('back_parcel','skin_mintpost'),('back_jets','skin_star'),('head_crown','skin_dewdrop')) AS mapping(old_id,skin)
 WHERE e.reward_cosmetic=mapping.old_id;
