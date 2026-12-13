-- Rows for the page budget test (PageBudgetTests): run once, before the pages are asked, with the id of the test person as $1.
-- Made-up data only (SEC-06). Every list of the app has 10 000 rows here, so a page that asks in a loop or draws everything is red.
-- Rooms: 20. Things: 10 000 spread over the rooms in every state, a quarter with no room. Offers: three for each of the first 10 000 things' every second one (about 15 000).
insert into rooms (id, user_id, name, sort)
select gen_random_uuid(), $1, 'Room ' || g, g from generate_series(1, 20) g;

insert into items (id, user_id, room_id, title, note, importance, quantity, state, paid_cents, bought_on, created_at, updated_at)
select gen_random_uuid(), $1, case when g % 4 = 0 then null else (select id from rooms where user_id = $1 and sort = 1 + g % 20) end,
       'Thing ' || g || ' & more', 'Note ' || g, 1 + g % 3, 1 + g % 4, (array['idea', 'idea', 'bought', 'dropped'])[1 + g % 4],
       case when g % 4 = 2 then 10000 + g else null end, case when g % 4 = 2 then date '2026-01-01' + (g % 300) else null end,
       now() - g * interval '1 minute', now()
from generate_series(1, 10000) g;

insert into offers (id, user_id, item_id, title, url, price_cents, note)
select gen_random_uuid(), $1, i.id, 'Offer ' || n, 'https://shop' || n || '.example.com/item', 5000 + (row_number() over ())::int % 90000, ''
from (select id from items where user_id = $1 order by id limit 5000) i, generate_series(1, 3) n;
