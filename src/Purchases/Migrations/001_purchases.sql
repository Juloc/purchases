-- The household's purchase list (PLAN section 3, slice W1): rooms, things to buy and the offers for each thing.
-- Every row carries user_id, the owner (DATA-03), and every link between rows is a composite key with it, so a row can never point at another person's row.
-- Deleting the person deletes what they wrote (AUTH-12). Money is whole cents in a bigint.
create table rooms (
  id          uuid primary key,
  user_id     uuid not null references users (id) on delete cascade,
  name        text not null,
  sort        int not null default 0,
  created_at  timestamptz not null default now(),
  unique (id, user_id)
);
create index rooms_user_idx on rooms (user_id, sort, id);

create table items (
  id               uuid primary key,
  user_id          uuid not null references users (id) on delete cascade,
  room_id          uuid,
  title            text not null,
  note             text not null default '',
  importance       smallint not null default 2 check (importance between 1 and 3),
  quantity         smallint not null default 1 check (quantity between 1 and 999),
  state            text not null default 'idea' check (state in ('idea', 'chosen', 'bought', 'dropped')),
  chosen_offer_id  uuid,
  paid_cents       bigint check (paid_cents is null or paid_cents >= 0),
  bought_on        date,
  created_at       timestamptz not null default now(),
  updated_at       timestamptz not null default now(),
  unique (id, user_id),
  -- a room is only deleted when it is empty (the service says so); the key stops a delete that would take things with it
  foreign key (room_id, user_id) references rooms (id, user_id) on delete restrict
);
create index items_user_idx on items (user_id, room_id, id);

create table offers (
  id          uuid primary key,
  user_id     uuid not null references users (id) on delete cascade,
  item_id     uuid not null,
  title       text not null,
  url         text not null default '',
  price_cents bigint check (price_cents is null or price_cents >= 0),
  note        text not null default '',
  created_at  timestamptz not null default now(),
  unique (id, user_id),
  foreign key (item_id, user_id) references items (id, user_id) on delete cascade
);
create index offers_item_idx on offers (user_id, item_id);

-- the picked offer of a thing; when that offer goes, only the pick goes (the column list needs PostgreSQL 15)
alter table items add foreign key (chosen_offer_id, user_id) references offers (id, user_id) on delete set null (chosen_offer_id);
