# Anschaffungen (folder `wishlist`): state

2026-12-13. **W1 built** on branch `w1-list` (not merged): one signed-in person keeps the household's purchase list. The example feature of the base (Items, a to-do list) is gone.

- **Built:** rooms (list, create, rename, reorder, delete when empty), things (overview with sums, detail with offers, create, update, drop and take back, mark bought with paid price and day, undo bought, delete), offers (create, update, delete, pick). Pages: Übersicht at `/`, new thing, thing detail, edit, bought, delete (Confirm), offers (add, edit, delete, pick), rooms under settings (`/settings/rooms`). Schema: `Migrations/001_purchases.sql` (rooms, items, offers; every row has `user_id`, composite keys). Sums are pure logic in `Logic/Sums.cs`, money parsing in `Logic/Money.cs`.
- **Tests:** the sum rule, money parsing, and DATA-03 isolation (person B gets "not found" for A's room, thing and offer on read, update, pick, delete). No page tests.
- **Not in W1 (PLAN):** sharing (`lists`, `list_shares`), likes, comments, pictures and files, the link preview (no outbound call), the saving goal and the Geld page, the household's people.
- **Money rule as built:** the price of a thing is (paid, if bought, else the picked offer, else the lowest offer) times the quantity, so the paid price is entered per piece.
- **Mockups:** `docs/mockup-*.png`. Not built from them: avatars, likes, the conversation, the saving-goal bar, the "Geld" place (later slices).
- **Not checked:** dark mode, the pictures of the walkthrough, a phone at 375 px by eye (see the report of the build).
