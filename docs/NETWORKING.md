# Networking (browser server and Unity P2P)

The repository has two separate connection methods:

- **Unity client — P2P only.** There is no server URL, no LAN-server discovery and
  no connection test. Peers on the same LAN find each other over UDP 3002 and use a
  direct TCP mesh. See [P2P.md](P2P.md). Unity cannot join a browser server room.
- **Browser client — Node server.** Open the URL printed by `node server/index.js`;
  no URL field is needed because the browser loads the page from that same server.

## Browser server

```bash
node server/index.js
```

It listens on all interfaces and prints the addresses you can share:

```
Catch the Troublemaker -> http://localhost:3000
  LAN: http://192.168.1.20:3000   (same Wi-Fi only)
```

### Same device

Open `http://localhost:3000`.

### Different machine on the same Wi-Fi/LAN

1. Connect both machines to the same Wi-Fi/LAN.
2. Open the host's LAN URL (for example `http://192.168.1.20:3000`) in the browser.
3. Allow Node.js through the host firewall (TCP port 3000).

### Different networks (mobile data, another house, internet)

A LAN address cannot be reached from another network. Publish port 3000 with a
tunnel or deploy the Node server to a cloud host:

```bash
# Cloudflare Tunnel
cloudflared tunnel --url http://localhost:3000

# or ngrok
ngrok http 3000
```

Use the printed public URL in every browser. For a cloud deployment, start with
`node server/index.js`, bind to `0.0.0.0` (the Node default) and respect `PORT`
(already implemented). The server sends permissive CORS headers.

## Quick checklist (browser)

| Symptom | Most likely cause |
| --- | --- |
| `http://localhost:3000` fails on a second machine | `localhost` means that machine; use the host's LAN/public URL |
| `http://192.168.x.x:3000` fails on mobile data | LAN IP is not routable from mobile data; use a tunnel/cloud URL |
| Browser page loads but the lobby does not update | Server not running, wrong URL, or firewall blocking port 3000 |
| Works on host but not on another LAN machine | Firewall blocking port 3000, or different Wi-Fi/subnet |

## Unity P2P checklist

| Symptom | Most likely cause |
| --- | --- |
| No peers appear after joining a code | Different Wi-Fi/subnet, guest Wi-Fi/client isolation, or a firewall blocking UDP 3002 / the TCP mesh |
| START stays disabled | Fewer than 2 real players, a missing role, or fewer than two chosen families |
| A peer disappears mid-match | Explicit leave/quit, or no heartbeat for 6 seconds |
