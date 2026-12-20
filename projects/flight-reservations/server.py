from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
import json
import sqlite3
from pathlib import Path
from urllib.parse import urlparse


ROOT = Path(__file__).resolve().parent
DB_DIR = ROOT / "database"
DB_PATH = DB_DIR / "flight_reservation.db"
SCHEMA_PATH = DB_DIR / "schema.sql"
PUBLIC_DIR = ROOT / "public"

ALLOWED_VIEWS = {
    "passenger-reservations": "view_passenger_reservations",
    "passenger-flight-payments": "view_passenger_flight_payments",
    "paid-reservations": "view_paid_reservations",
}


def get_connection():
    conn = sqlite3.connect(DB_PATH)
    conn.row_factory = sqlite3.Row
    conn.execute("PRAGMA foreign_keys = ON")
    return conn


def initialize_database():
    DB_DIR.mkdir(exist_ok=True)
    if DB_PATH.exists():
        return

    with get_connection() as conn:
        conn.executescript(SCHEMA_PATH.read_text(encoding="utf-8"))


def rows_to_dicts(rows):
    return [dict(row) for row in rows]


class FlightHandler(SimpleHTTPRequestHandler):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=str(PUBLIC_DIR), **kwargs)

    def send_json(self, payload, status=200):
        body = json.dumps(payload, ensure_ascii=False).encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def read_json_body(self):
        length = int(self.headers.get("Content-Length", 0))
        if length == 0:
            return {}
        raw = self.rfile.read(length).decode("utf-8")
        return json.loads(raw)

    def do_GET(self):
        parsed = urlparse(self.path)
        path = parsed.path

        if path == "/api/dashboard":
            return self.handle_dashboard()

        if path.startswith("/api/views/"):
            view_key = path.rsplit("/", 1)[-1]
            return self.handle_view(view_key)

        return super().do_GET()

    def do_POST(self):
        parsed = urlparse(self.path)

        if parsed.path == "/api/flights":
            return self.handle_create_flight()

        self.send_json({"error": "Endpoint nuk ekziston."}, 404)

    def handle_dashboard(self):
        with get_connection() as conn:
            totals = {
                "passengers": conn.execute("SELECT COUNT(*) AS total FROM passengers").fetchone()["total"],
                "flights": conn.execute("SELECT COUNT(*) AS total FROM flights").fetchone()["total"],
                "reservations": conn.execute("SELECT COUNT(*) AS total FROM reservations").fetchone()["total"],
                "paid": conn.execute("SELECT COUNT(*) AS total FROM view_paid_reservations").fetchone()["total"],
            }
            flights = rows_to_dicts(conn.execute("SELECT * FROM flights ORDER BY departure_date").fetchall())
            paid_reservations = rows_to_dicts(
                conn.execute("SELECT * FROM view_paid_reservations ORDER BY reservation_id").fetchall()
            )

        self.send_json({
            "totals": totals,
            "flights": flights,
            "paidReservations": paid_reservations,
        })

    def handle_view(self, view_key):
        view_name = ALLOWED_VIEWS.get(view_key)
        if not view_name:
            return self.send_json({"error": "View nuk u gjet."}, 404)

        with get_connection() as conn:
            rows = rows_to_dicts(conn.execute(f"SELECT * FROM {view_name}").fetchall())

        self.send_json({
            "name": view_name,
            "rows": rows,
        })

    def handle_create_flight(self):
        try:
            data = self.read_json_body()
            required = ["flight_code", "origin", "destination", "departure_date", "price"]
            missing = [field for field in required if data.get(field) in (None, "")]
            if missing:
                return self.send_json({"error": "Ploteso te gjitha fushat."}, 400)

            with get_connection() as conn:
                conn.execute(
                    """
                    INSERT INTO flights (flight_code, origin, destination, departure_date, price)
                    VALUES (?, ?, ?, ?, ?)
                    """,
                    (
                        data["flight_code"].strip(),
                        data["origin"].strip(),
                        data["destination"].strip(),
                        data["departure_date"].strip(),
                        float(data["price"]),
                    ),
                )

            self.send_json({"message": "Fluturimi u shtua me sukses."}, 201)
        except sqlite3.IntegrityError as exc:
            self.send_json({"error": str(exc)}, 400)
        except ValueError:
            self.send_json({"error": "Cmimi duhet te jete numer."}, 400)
        except json.JSONDecodeError:
            self.send_json({"error": "JSON i pavlefshem."}, 400)


if __name__ == "__main__":
    initialize_database()
    server = ThreadingHTTPServer(("localhost", 8000), FlightHandler)
    print("Serveri u hap ne http://localhost:8000")
    print("Shtyp Ctrl+C per ta ndalur.")
    server.serve_forever()
