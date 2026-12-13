-- Rows for the page budget test (PageBudgetTests): run once, before the pages are asked, with the id of the test person as $1. One statement (the test sends it as one command).
-- Made-up data only (SEC-06). 20 rooms, 10 000 things spread over them (a quarter in no room) in every state, and three offers for each of 5000 things.
with r as (
  insert into rooms (id, user_id, name, sort)
  select gen_random_uuid(), $1, 'Room ' || g, g from generate_series(1, 20) g
  returning id, sort
), i as (
  insert into items (id, user_id, room_id, title, note, importance, quantity, state, paid_cents, bought_on, created_at, updated_at)
  select gen_random_uuid(), $1, case when g % 4 = 0 then null else (select r.id from r where r.sort = 1 + g % 20) end,
         'Thing ' || g || ' & more', 'Note ' || g, 1 + g % 3, 1 + g % 4, (array['idea', 'idea', 'bought', 'dropped'])[1 + g % 4],
         case when g % 4 = 2 then 10000 + g else null end, case when g % 4 = 2 then date '2026-01-01' + (g % 300) else null end,
         now() - g * interval '1 minute', now()
  from generate_series(1, 10000) g
  returning id
)
insert into offers (id, user_id, item_id, title, url, price_cents, note)
select gen_random_uuid(), $1, t.id, 'Offer ' || n, 'https://shop' || n || '.example.com/item', 5000 + (row_number() over ())::int % 90000, ''
from (select id from i limit 5000) t, generate_series(1, 3) n;
