# Anschaffungen (folder `wishlist`): plan (2026-12-11)

Plan only. Nothing is built, no repository exists. Building starts only after the owner's yes.

**What changed on 2026-12-11:** the first draft planned a gift list (each person wishes, the others reserve in secret). The owner said that is not what he meant: the app is the family's **shared list of things to buy for the home** (curtains, a dining table, a new door). He chose an app of its own named "Anschaffungen" (section 10). The gift list is dropped; it is not planned anywhere.

The repository is `purchases` (the plan was first written in the folder `wishlist`). The visible name is "Anschaffungen".

Mockups: `docs/mockup-*.png` (made-up items, light, 375 px and 1440 px), rendered from `docs/mockup/*.html` (they link the base kit by a relative path).

## 1. What the app is for

The household keeps one list of what it wants to buy, sorted by room. For each thing the family collects offers (shop links with picture and price), votes for the one they like, and picks one. The app adds it all up: what everything costs, what is bought, and how far the savings are towards the goal.

What it must do well:

- **Write a wish in seconds:** title and room; paste a shop link and the app fills picture, title and price.
- **Compare offers:** several links per thing side by side, the family votes, one is picked.
- **Know the money:** the sum per room and in total, bought against still open, the saving goal and how much is put aside.
- **Decide together:** everyone of the household sees, adds, votes and comments.
- **By room:** Wohnzimmer, Küche, Flur; later the rooms come from the app `home`.

## 2. Main screens

| Screen | What it shows |
|---|---|
| **Übersicht** (start) | the money card on top (open sum, bought, saving goal with a bar); below the things grouped by room: picture, title, state (Idee, Ausgesucht, Gekauft), price or "ca." price, who likes it, number of offers. Filter by state; sort by importance or price. Wide: rooms as a side list, the money card as a side panel. |
| **Ein Ding** (detail) | title, room, importance (1 to 3), note (sizes: "2,40 m breit"), the offers as cards side by side: picture, shop, price, note, who likes it, "Aussuchen"; the picked one marked. Comments below. Buttons: "Angebot hinzufügen", "Gekauft" (asks the price paid and the day). |
| **Angebot hinzufügen** (sheet) | field "Link einfügen", then the preview (picture, title, price, shop) to accept or correct; or by hand without link. |
| **Geld** | the saving goal (amount and day), what is put aside (typed in, later read from a finance account), sums per room, the bought things with the price paid. |
| Settings | rooms (name, order), the household's people (sharing), link preview on or off. |

The app opens in a JulOS window; on the phone the places are a bottom bar: Übersicht, Geld, and the add button.

## 3. Data (plain SQL, DATA-01)

One list is one household. It belongs to the person who made it and is shared with the others with "change" (the finance share pattern, section 8.1). Everything made on the list belongs to the list (the second half of DATA-03: the app's rules make it part of the shared row), with `created_by` for who did it.

```sql
create table lists (
  id uuid primary key, user_id uuid not null references users(id) on delete cascade,   -- the owner of the household list
  title text not null,
  goal_cents bigint, goal_day date, saved_cents bigint not null default 0,              -- the saving goal and what is put aside
  created_at timestamptz not null, updated_at timestamptz not null);

create table list_shares (            -- the finance pattern: one list, one person, mode read or change, invited then active
  list_id uuid references lists(id) on delete cascade, person_id uuid references users(id) on delete cascade,
  mode text not null check (mode in ('read','change')), state text not null check (state in ('invited','active')),
  invited_at timestamptz not null, accepted_at timestamptz, primary key (list_id, person_id));

create table rooms (
  id uuid primary key, list_id uuid not null, user_id uuid not null,   -- user_id = the list's owner, composite FK
  name text not null, sort int not null, home_room text);              -- home_room: the id of the room in `home`, later

create table items (                  -- a thing to buy
  id uuid primary key, list_id uuid not null, user_id uuid not null, room_id uuid,
  title text not null, note text, importance smallint not null default 2 check (importance between 1 and 3),
  quantity smallint not null default 1,
  state text not null check (state in ('idea','chosen','bought','dropped')),
  chosen_offer_id uuid, paid_cents bigint, bought_on date,
  created_by uuid references users(id) on delete set null, created_at timestamptz not null, updated_at timestamptz not null);

create table offers (                 -- one shop link or a firm's offer for an item
  id uuid primary key, item_id uuid not null, user_id uuid not null,
  title text not null, url text, shop_host text, price_cents bigint, currency text not null default 'EUR',
  picture_file_id uuid,               -- a file of the base's file part (FILE-01), thumbnail by FILE-06
  note text, created_by uuid, created_at timestamptz not null);

create table likes (                  -- who likes which offer (or the item itself, offer_id null)
  item_id uuid not null, offer_id uuid, person_id uuid not null references users(id) on delete cascade,
  created_at timestamptz not null, unique nulls not distinct (item_id, offer_id, person_id));

create table comments (
  id uuid primary key, item_id uuid not null, user_id uuid not null, author_id uuid, text text not null,
  created_at timestamptz not null);

create table link_previews (          -- cache of fetched shop pages, per person, 7 days
  user_id uuid not null, url_hash bytea not null, title text, price_cents bigint, currency text, shop_host text,
  picture_file_id uuid, fetched_at timestamptz not null, primary key (user_id, url_hash));
```

The sums are computed, never stored: an item's price is the paid price if bought, else the picked offer's, else the lowest offer's (shown as "ca."), times the quantity. Open = idea + chosen; bought = bought; dropped counts nowhere.

## 4. Who sees and does what

| | Owner of the list | Household member (change) | Read only (e.g. a grown child) |
|---|---|---|---|
| See everything of the list | yes | yes | yes |
| Add, change items and offers, pick, mark bought | yes | yes | no |
| Like and comment | yes | yes | yes |
| Saving goal and saved amount | yes | yes | see |
| Delete an item for good, rooms, share, end a share | yes | no (may set "verworfen") | no |

As finance: deleting and sharing stay with the owner (DATA-03); a member's write resolves the list's owner inside its own transaction, never from the request; the same 404 for "does not exist" and "not shared with you". A person may also keep a second list for themselves alone (a list not shared).

## 5. The link preview (an outbound call, planned safe and bounded)

Only when a person pastes a link into "Angebot hinzufügen" or presses "Vorschau holen"; never in the background.

1. **Only the link leaves.** No cookie, no referrer, no person's name, no session, a fixed `User-Agent` with the app's name. Tracking parameters (`utm_*`, `fbclid`, `gclid`) are cut off before the call and before storing. The sheet says in one line: "Die App ruft diese Seite einmal ab. Von dir wird nichts mitgeschickt."
2. **Address rules** (as finance ARCHITECTURE 13.7, the same code): https on port 443 only, a valid host name, no IP literal, no `localhost`, `.local`, `.lan`, `.internal`; the connection goes only to **public addresses**, checked in the connect itself (DNS rebinding buys nothing); redirects followed by hand, at most 3, each checked again.
3. **Small and quick:** 6 s per request, 15 s in all; the body read to at most 512 KB including decompression; only `text/html`.
4. **Read only meta tags** with a small bounded scanner, no HTML parser, no script: `og:title`, `og:image`, `product:price:amount` / `og:price:amount` with currency, else `<title>`. Text cut to 200 characters, control characters removed, shown through the writer (SEC-05).
5. **The picture:** the `og:image` address under the same rules, at most 2 MB, checked by its bytes (png, jpeg, webp; never SVG), stored as a file of the list's owner through the base's file part; thumbnail by FILE-06. The shop's image is never linked into a page (`img-src 'self'`).
6. **Limits:** 10 previews per minute and person, 2 at a time for the installation, a cache per person for 7 days, an admin switch `purchases.link_preview` (on by default) that turns every outbound call off.
7. **When it fails** (many large shops refuse robots): "Keine Vorschau, bitte selbst ausfüllen", the link is kept, a picture can be added by upload or camera. No error text of the other site is shown.
8. Audit: `offer.preview_fetched` with the host only.

The AI gateway is not used for this: it would send the page to one more place.

## 6. Neighbours

- **home:** the rooms of the flat. Once `home` exists and is connected (CONTRACT-03), a room here may point at a room there (`home_room`), and `home` may show the things planned for a room. Until then rooms are typed here.
- **renovate:** keeps the works and firms of a renovation. A thing to buy that belongs to a renovation (the new door) stays here; renovate later shows it through a connection and counts it into its budget. Nothing is kept twice. To be agreed with the renovate plan before either builds that part.
- **finance:** later the saved amount may be read from a savings account (a connection, read only). Until then it is typed in.
- **todo / calendar:** not needed in 1.0.

## 7. Base parts it uses

From `base/docs/MAP.md` and `GUIDE-CONTENTS.md`:

- `Base.Service` services with permissions, `RequestScope`, step-up (`StepUpRule`) for sharing a list.
- `Base.Ui` kit: `PageHead`, `Card`, `Badge`, `Capsule`, `EmptyState`, `Tabs`, `ActionBar`, `Button`, `DialogCard`, `Confirm`, `Form` (text, area, number, date, search), `FormSegmented`, `FormSelect`, `Avatar`, the sheet, the phone bar; the explorer `Table` with sort, panel and row menu (decision 421) for the "Geld" list and a table view of all things.
- Files (FILE-01 to FILE-06): pictures of offers, upload and camera, thumbnails; the seam `IFileAccess` so a member sees the pictures of the shared list.
- Notifications (SHELL-05): "Anna hat ein Angebot für Esstisch hinzugefügt" (switchable, a digest at most once a day).
- A widget for the desk (SHELL-04): "Sparziel 62 %".
- Installed by JulOS (decision 370), shared PostgreSQL, desk icon (decision 414).
- The tool door (1.3) later.

## 8. What base or JulOS lacks

Under C-14 (rules 2.2), the build chat makes each missing part itself, directly in base: on its own branch from base's `dev`, with base's tests. The base chief checks and merges it, and this app uses it through a base dev tag. No copy of a part lives in this app. Before building, look whether base or another app has it by then.

1. **The share helper for rows** (one list, one person, read or change, invited then active, isolation tests both ways). finance designs it in its milestone 8; this app is the second user, so it moves into the base (CODE-07).
2. **A people picker:** the persons with a role in the app that every signed-in person may read (id, name, avatar colour). finance asked for it too.
3. **A household:** "the family" as one thing an app can share with in one step, instead of person by person. Today it is people one by one; enough for 1.0, worth a base question.
4. **A safe outbound fetch:** base 2.0.1-dev.8 has the guard (`Base.Web.Net.Outbound`, SEC-09: `OutboundRules`, `CheckAddress`, `CreateHandler`, public addresses only, checked at the connect). Still missing there: hand redirects with a re-check and a bounded body reader for one fetch; built in base when W3 starts if base has not got them.
5. **Money text and money field** (euro, cents, thousands): base has none; renovate, finance, receipts and gehalt need it too.

## 9. Slices of building (after the owner's yes)

| Slice | What | Done when |
|---|---|---|
| W0 | app from `base/scripts/new-app.sh`, repository (private, name agreed), `dev` branch, docs, LESSONS read | the empty app runs and installs from the JulOS store |
| W1 | one list, rooms, items, offers by hand, pick, bought with paid price, the sums | one person keeps the list on phone and wide, light and dark, sums checked by tests |
| W2 | sharing with the household (share helper), likes, comments, notices | two test persons edit one list; a third without share gets 404 everywhere |
| W3 | link preview (section 5); the safe outbound fetch is built in base first (section 8) | the address table test passes; a made-up local shop page fills the sheet; a refused page fails quietly |
| W4 | money page: saving goal, saved amount, per room, widget | goal and bar right at 0 %, partial and over 100 % |
| later | rooms from `home`, purchases shown in `renovate`, saved amount from `finance` | each its own plan and the owner's yes |

Review: W2 and W3 get the `review-light` skill (who sees what; outbound calls).

## 10. Decisions of the owner (2026-12-11)

- **What it is:** a shared family list of things to buy for the home, not a gift list. "Ist das nicht wie unsere Familien-Wunschliste, z. B. Vorhänge und Esstisch und neue Tür."
- **Where it belongs:** an app of its own, "Anschaffungen" (not part of renovate, no gifts in it).
- **What matters (all four chosen):** sum and saving goal; sorted by room; several offers per thing to compare; voting in the family.
- **Name of the repository:** `purchases` (2026-12-13, through the coordinator's form); private first, making it public is asked later.
- **Link preview:** "Ja, mit Grenzen" (2026-12-13): the app may fetch shop pages itself, bounded as section 5, with the admin switch.
- **Build:** yes, 2026-12-13 ("Anschaffungen" ticked under "Welche dürfen jetzt anfangen zu bauen?"). W0 done the same evening (repository `Juloc/purchases`, private, from base 2.0.1-dev.8).
