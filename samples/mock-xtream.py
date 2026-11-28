"""
A tiny fake Xtream Codes server for trying Faded Streamz's Live TV, Movies and Series without a real provider.

    python samples/mock-xtream.py            # serves http://127.0.0.1:8765

Then in Faded Streamz (⚙): server http://127.0.0.1:8765, username demo, password demo.
Movies and episodes redirect to public test streams; posters are generated on the fly.
"""
import json
import struct
import sys
import time
import urllib.parse
import zlib
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

PORT = int(sys.argv[1]) if len(sys.argv) > 1 else 8765
USER, PASSWORD = "demo", "demo"
HERE = Path(__file__).resolve().parent

STREAMS = [
    "https://test-streams.mux.dev/x36xhzz/x36xhzz.m3u8",
    "https://devstreaming-cdn.apple.com/videos/streaming/examples/img_bipbop_adv_example_fmp4/master.m3u8",
]
LIVE = [
    ("Apple HLS test (bip-bop)", STREAMS[1], "test.bipbop", "Test streams"),
    ("Mux test stream", STREAMS[0], "test.mux", "Kids"),
]

MOVIE_CATEGORIES = [("1", "Action"), ("2", "Comedy"), ("3", "Documentary"), ("4", "Family")]
MOVIE_TITLES = [
    "Midnight Express Lane", "The Copper Harbor", "Echoes of Tomorrow", "Paper Moons", "Iron Orchard",
    "The Last Lighthouse", "Quiet Thunder", "Neon Valley", "A Map of Clouds", "The Glass Garden",
    "Northbound", "Salt and Silver", "The Lantern Keeper", "Wild Frequencies", "Velvet Circuit",
    "Under the Pines", "Rusty Gears", "Ocean Avenue", "Starlight Diner", "The Long Weekend",
]
SERIES = [
    ("The Harbor Files", "1", 3, 6), ("Kitchen Confidential Club", "2", 2, 5),
    ("Planet Quiet", "3", 2, 4), ("Robot Neighbours", "4", 3, 8), ("Night Shift", "1", 1, 6),
]
SERIES_CATEGORIES = [("1", "Drama"), ("2", "Reality"), ("3", "Documentary"), ("4", "Kids")]
NOW = int(time.time())


def movies():
    return [
        {
            "num": i + 1, "name": f"{title} ({2005 + i % 19})", "stream_type": "movie", "stream_id": 100 + i,
            "stream_icon": f"http://127.0.0.1:{PORT}/poster/m{100 + i}.png", "rating": f"{5 + (i * 7) % 50 / 10:.1f}",
            "added": str(NOW - i * 86400 * 3), "category_id": MOVIE_CATEGORIES[i % len(MOVIE_CATEGORIES)][0],
            "container_extension": "mp4",
        }
        for i, title in enumerate(MOVIE_TITLES)
    ]


def series():
    return [
        {
            "num": i + 1, "name": name, "series_id": 500 + i, "cover": f"http://127.0.0.1:{PORT}/poster/s{500 + i}.png",
            "plot": f"{name} follows a small group of people through {seasons} seasons of surprises.",
            "genre": SERIES_CATEGORIES[int(cat) - 1][1], "releaseDate": f"{2012 + i}-03-01",
            "rating": f"{6 + i * 0.6:.1f}", "last_modified": str(NOW - i * 3600), "category_id": cat,
        }
        for i, (name, cat, seasons, _) in enumerate(SERIES)
    ]


def series_info(series_id):
    i = series_id - 500
    if not 0 <= i < len(SERIES):
        return {"seasons": [], "info": [], "episodes": []}
    name, cat, seasons, per_season = SERIES[i]
    episodes = {
        str(s): [
            {
                "id": str(series_id * 1000 + s * 100 + e), "episode_num": e, "season": s,
                "title": f"Chapter {e}", "container_extension": "mp4",
                "info": {"plot": f"Season {s}, episode {e} of {name}.", "duration": "00:2{}:00".format(e % 10)},
            }
            for e in range(1, per_season + 1)
        ]
        for s in range(1, seasons + 1)
    }
    return {
        "seasons": [{"season_number": s, "name": f"Season {s}"} for s in range(1, seasons + 1)],
        "info": {"name": name, "plot": series()[i]["plot"], "genre": SERIES_CATEGORIES[int(cat) - 1][1],
                 "cast": "Alex Doe, Sam Roe", "director": "Jordan Poe", "releaseDate": series()[i]["releaseDate"],
                 "backdrop_path": [f"http://127.0.0.1:{PORT}/poster/b{series_id}.png"]},
        "episodes": episodes,
    }


def movie_info(vod_id):
    m = next((m for m in movies() if m["stream_id"] == vod_id), None)
    if m is None:
        return {"info": [], "movie_data": []}
    return {
        "info": {"name": m["name"], "plot": f"An original story about {m['name'].split(' (')[0].lower()}.",
                 "genre": dict(MOVIE_CATEGORIES)[m["category_id"]], "director": "Riley Stone",
                 "cast": "Casey Lane, Morgan Hale, Taylor Brook", "duration": "01:3{}:00".format(vod_id % 10),
                 "releasedate": m["name"][-5:-1] + "-06-15",
                 "backdrop_path": [f"http://127.0.0.1:{PORT}/poster/b{vod_id}.png"]},
        "movie_data": {"stream_id": vod_id, "name": m["name"], "container_extension": "mp4"},
    }


def poster_png(key, width=300, height=450):
    """A simple two-colour gradient PNG, different for every key."""
    h = zlib.crc32(key.encode())
    top = ((h >> 16) & 255, (h >> 8) & 255, h & 255)
    bottom = tuple(c // 4 for c in top)
    rows = bytearray()
    for y in range(height):
        t = y / (height - 1)
        pixel = bytes(int(a + (b - a) * t) for a, b in zip(top, bottom))
        rows += b"\x00" + pixel * width

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(bytes(rows), 6)) + chunk(b"IEND", b""))


class Handler(BaseHTTPRequestHandler):
    def log_message(self, fmt, *args):
        sys.stderr.write("%s\n" % (fmt % args))

    def send(self, body, content_type="application/json", status=200):
        if isinstance(body, (dict, list)):
            body = json.dumps(body).encode()
        elif isinstance(body, str):
            body = body.encode()
        self.send_response(status)
        self.send_header("Content-Type", content_type)
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self):
        url = urllib.parse.urlparse(self.path)
        q = {k: v[0] for k, v in urllib.parse.parse_qs(url.query).items()}
        parts = url.path.strip("/").split("/")

        if parts[0] == "poster":
            return self.send(poster_png(parts[1]), "image/png")

        if parts[0] in ("movie", "series") and len(parts) == 4:
            if parts[1:3] != [USER, PASSWORD]:
                return self.send("unauthorised", "text/plain", 401)
            stream_id = int(parts[3].split(".")[0])
            self.send_response(302)
            self.send_header("Location", STREAMS[stream_id % 2])
            self.end_headers()
            return

        if q.get("username") != USER or q.get("password") != PASSWORD:
            return self.send({"user_info": {"auth": 0}}, status=401)

        if url.path == "/get.php":
            lines = ["#EXTM3U"]
            for name, stream, tvg, group in LIVE:
                lines += [f'#EXTINF:-1 tvg-id="{tvg}" tvg-name="{name}" group-title="{group}",{name}', stream]
            for m in movies()[:3]:  # real panels also list some VOD in the playlist
                lines += [f'#EXTINF:-1 tvg-logo="{m["stream_icon"]}" group-title="Movies",{m["name"]}',
                          f"http://127.0.0.1:{PORT}/movie/{USER}/{PASSWORD}/{m['stream_id']}.mp4"]
            return self.send("\n".join(lines) + "\n", "audio/x-mpegurl")

        if url.path == "/xmltv.php":
            guide = HERE / "test-guide.xml"
            return self.send(guide.read_bytes() if guide.exists() else b"<tv/>", "application/xml")

        if url.path == "/player_api.php":
            action = q.get("action")
            if action == "get_vod_categories":
                return self.send([{"category_id": c, "category_name": n, "parent_id": 0} for c, n in MOVIE_CATEGORIES])
            if action == "get_vod_streams":
                return self.send(movies())
            if action == "get_vod_info":
                return self.send(movie_info(int(q.get("vod_id", 0))))
            if action == "get_series_categories":
                return self.send([{"category_id": c, "category_name": n, "parent_id": 0} for c, n in SERIES_CATEGORIES])
            if action == "get_series":
                return self.send(series())
            if action == "get_series_info":
                return self.send(series_info(int(q.get("series_id", 0))))
            return self.send({"user_info": {"username": USER, "auth": 1, "status": "Active"},
                              "server_info": {"url": "127.0.0.1", "port": str(PORT)}})

        self.send({"error": "not found"}, status=404)


if __name__ == "__main__":
    print(f"Mock Xtream server on http://127.0.0.1:{PORT}  (username {USER}, password {PASSWORD})")
    ThreadingHTTPServer(("127.0.0.1", PORT), Handler).serve_forever()
