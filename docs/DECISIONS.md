# Decisions of Anschaffungen

One line each: what was decided and why. A GUIDE point this app does not follow is named here with its reason.

- **2026-12-13: migrations 001 to 003 of the base's example were replaced by one `001_purchases.sql`.** The app was never deployed, so no database holds the old scripts; the example's table `sk_items` is not part of the app.
- **2026-12-13: a room's key to its things is `on delete restrict`, not cascade.** A room is deleted only when empty (the service says `room.not_empty`); a cascade would let a wrong delete take things with it.
- **2026-12-13: the paid price is per piece.** The PLAN rule is (paid, else picked, else lowest) times quantity, built as written.
- **2026-12-13: the overview reads up to 500 things whole and sums them in code.** A household list is small; LIST-01's bound is the 500; the filter does not change the sums.
