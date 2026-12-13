# Anschaffungen

Anschaffungen is a self-hosted list of what the household wants to buy: sorted by room, with the offers you found for each thing, one picked, and the sums at a glance. It runs on your own server and works on a phone or in any browser.

## What it does

- **Write down what you want to buy.** A thing has a title, a room, how important it is (1 to 3), how many you need and a note for sizes and wishes.
- **Collect offers.** Add several offers to a thing: the shop or firm, a link, the price and a note. Pick the one you want; the thing then counts with that price.
- **Know the money.** The overview shows what is still open and what is already bought, per room and in total. A thing with no pick counts with its cheapest offer, marked "ca.". Things you dropped count nowhere.
- **Mark it bought.** Enter the price you really paid and the day. Changed your mind? Take the purchase back.
- **By room.** Wohnzimmer, Küche, Flur: you make the rooms yourself and put them in your order.
- **Use it like an app.** Install it on the home screen of your phone; it follows your light or dark setting and speaks German and English.

This first version is for one signed-in person. Sharing the list with the household, pictures, likes, comments and a saving goal are planned, not built yet.

## Install

You need Docker with Compose. In the folder of this repository:

```bash
docker compose up -d --build
```

```bash
docker compose logs app
```

Open `http://localhost:8080`. At the first start the setup asks for the setup code from the log, then creates the first account
(password, authenticator app, recovery codes). There is nothing to configure in files: the settings live in the app.

For anything but this machine, put a reverse proxy with HTTPS in front and set its address in the app (Settings, Installation, trusted proxies).

**If nobody can sign in** (for example the hub took the administrator's role): create an empty file `emergency` in the data folder and restart the app, `docker compose exec app touch /data/emergency && docker compose restart app`. Read the emergency code in the log (`docker compose logs app`), open `/emergency` within 30 minutes and make a new administrator. The file is deleted at the start and the code works once.

**Update:** get the new version of the repository and run `docker compose up -d --build` again; the database is brought up to date at the start.

**Backup:** everything worth keeping is in two volumes, `db` (the database) and `data` (the server's key file). Back up both.

## More

- Working on Anschaffungen: [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md)
- What changed in each version: [CHANGELOG.md](CHANGELOG.md)
- The rules of the app family: [base/RULES.md](base/RULES.md)
