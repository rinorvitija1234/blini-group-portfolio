PRAGMA foreign_keys = ON;

DROP VIEW IF EXISTS view_passenger_reservations;
DROP VIEW IF EXISTS view_passenger_flight_payments;
DROP VIEW IF EXISTS view_paid_reservations;

DROP TRIGGER IF EXISTS trg_flight_price_insert_positive;
DROP TRIGGER IF EXISTS trg_flight_price_update_positive;
DROP TRIGGER IF EXISTS trg_payment_amount_insert_positive;
DROP TRIGGER IF EXISTS trg_block_delete_paid_reservation;

DROP TABLE IF EXISTS payments;
DROP TABLE IF EXISTS reservations;
DROP TABLE IF EXISTS flights;
DROP TABLE IF EXISTS passengers;

CREATE TABLE passengers (
  passenger_id INTEGER PRIMARY KEY AUTOINCREMENT,
  full_name TEXT NOT NULL,
  email TEXT NOT NULL UNIQUE,
  phone TEXT NOT NULL
);

CREATE TABLE flights (
  flight_id INTEGER PRIMARY KEY AUTOINCREMENT,
  flight_code TEXT NOT NULL UNIQUE,
  origin TEXT NOT NULL,
  destination TEXT NOT NULL,
  departure_date TEXT NOT NULL,
  price REAL NOT NULL
);

CREATE TABLE reservations (
  reservation_id INTEGER PRIMARY KEY AUTOINCREMENT,
  passenger_id INTEGER NOT NULL,
  flight_id INTEGER NOT NULL,
  reservation_date TEXT NOT NULL DEFAULT CURRENT_DATE,
  status TEXT NOT NULL CHECK (status IN ('Pending', 'Confirmed', 'Cancelled')),
  FOREIGN KEY (passenger_id) REFERENCES passengers(passenger_id),
  FOREIGN KEY (flight_id) REFERENCES flights(flight_id)
);

CREATE TABLE payments (
  payment_id INTEGER PRIMARY KEY AUTOINCREMENT,
  reservation_id INTEGER NOT NULL,
  amount REAL NOT NULL,
  payment_date TEXT NOT NULL DEFAULT CURRENT_DATE,
  status TEXT NOT NULL CHECK (status IN ('Paid', 'Unpaid', 'Refunded')),
  FOREIGN KEY (reservation_id) REFERENCES reservations(reservation_id)
);

CREATE TRIGGER trg_flight_price_insert_positive
BEFORE INSERT ON flights
FOR EACH ROW
WHEN NEW.price < 0
BEGIN
  SELECT RAISE(ABORT, 'Nuk lejohet futja e fluturimit me cmim negativ.');
END;

CREATE TRIGGER trg_flight_price_update_positive
BEFORE UPDATE OF price ON flights
FOR EACH ROW
WHEN NEW.price < 0
BEGIN
  SELECT RAISE(ABORT, 'Nuk lejohet ndryshimi i cmimit ne vlere negative.');
END;

CREATE TRIGGER trg_payment_amount_insert_positive
BEFORE INSERT ON payments
FOR EACH ROW
WHEN NEW.amount < 0
BEGIN
  SELECT RAISE(ABORT, 'Nuk lejohet pagese me shume negative.');
END;

CREATE TRIGGER trg_block_delete_paid_reservation
BEFORE DELETE ON reservations
FOR EACH ROW
WHEN EXISTS (
  SELECT 1
  FROM payments
  WHERE payments.reservation_id = OLD.reservation_id
    AND payments.status = 'Paid'
)
BEGIN
  SELECT RAISE(ABORT, 'Nuk mund te fshihet nje rezervim qe ka pagese te perfunduar.');
END;

INSERT INTO passengers (full_name, email, phone) VALUES
('Arta Krasniqi', 'demo24@example.invalid', '000000022'),
('Blerim Hoxha', 'demo25@example.invalid', '000000023'),
('Elira Dervishi', 'demo26@example.invalid', '000001190'),
('Noel Gashi', 'demo27@example.invalid', '000000024');

INSERT INTO flights (flight_code, origin, destination, departure_date, price) VALUES
('FL-101', 'Prishtine', 'Vjene', '2026-05-10', 129.99),
('FL-204', 'Tirane', 'Rome', '2026-05-12', 89.50),
('FL-315', 'Shkup', 'Berlin', '2026-05-17', 159.00),
('FL-420', 'Prishtine', 'Zurich', '2026-06-02', 210.00);

INSERT INTO reservations (passenger_id, flight_id, reservation_date, status) VALUES
(1, 1, '2026-04-20', 'Confirmed'),
(2, 2, '2026-04-21', 'Pending'),
(3, 3, '2026-04-22', 'Confirmed'),
(4, 4, '2026-04-24', 'Cancelled');

INSERT INTO payments (reservation_id, amount, payment_date, status) VALUES
(1, 129.99, '2026-04-20', 'Paid'),
(2, 89.50, '2026-04-21', 'Unpaid'),
(3, 159.00, '2026-04-22', 'Paid'),
(4, 210.00, '2026-04-24', 'Refunded');

CREATE VIEW view_passenger_reservations AS
SELECT
  p.passenger_id,
  p.full_name,
  p.email,
  r.reservation_id,
  r.reservation_date,
  r.status AS reservation_status
FROM passengers p
JOIN reservations r ON r.passenger_id = p.passenger_id;

CREATE VIEW view_passenger_flight_payments AS
SELECT
  p.full_name,
  f.flight_code,
  f.origin,
  f.destination,
  f.departure_date,
  f.price,
  r.status AS reservation_status,
  pay.amount,
  pay.status AS payment_status
FROM passengers p
JOIN reservations r ON r.passenger_id = p.passenger_id
JOIN flights f ON f.flight_id = r.flight_id
JOIN payments pay ON pay.reservation_id = r.reservation_id;

CREATE VIEW view_paid_reservations AS
SELECT
  r.reservation_id,
  p.full_name,
  f.flight_code,
  f.destination,
  pay.amount,
  pay.status AS payment_status
FROM reservations r
JOIN passengers p ON p.passenger_id = r.passenger_id
JOIN flights f ON f.flight_id = r.flight_id
JOIN payments pay ON pay.reservation_id = r.reservation_id
WHERE pay.status = 'Paid';
