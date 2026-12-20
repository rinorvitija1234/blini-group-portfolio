CREATE TABLE staff (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  username NVARCHAR(80) NOT NULL UNIQUE,
  full_name NVARCHAR(160) NOT NULL,
  role NVARCHAR(20) NOT NULL CHECK(role IN ('admin','manager','waiter')),
  password_hash NVARCHAR(200) NOT NULL,
  active BIT NOT NULL DEFAULT 1,
  created_at DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE dining_tables (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  name NVARCHAR(80) NOT NULL UNIQUE,
  seats INT NOT NULL DEFAULT 4,
  status NVARCHAR(20) NOT NULL DEFAULT 'free'
);

CREATE TABLE categories (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  name NVARCHAR(100) NOT NULL UNIQUE
);

CREATE TABLE menu_items (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  category_id BIGINT NOT NULL FOREIGN KEY REFERENCES categories(id),
  name NVARCHAR(160) NOT NULL,
  price DECIMAL(10,2) NOT NULL,
  vat_rate DECIMAL(5,2) NOT NULL DEFAULT 0.18,
  active BIT NOT NULL DEFAULT 1
);

CREATE TABLE orders (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  table_id BIGINT NOT NULL FOREIGN KEY REFERENCES dining_tables(id),
  waiter_id BIGINT NOT NULL FOREIGN KEY REFERENCES staff(id),
  status NVARCHAR(20) NOT NULL CHECK(status IN ('open','closed','cancelled')),
  subtotal DECIMAL(10,2) NOT NULL DEFAULT 0,
  discount DECIMAL(10,2) NOT NULL DEFAULT 0,
  vat DECIMAL(10,2) NOT NULL DEFAULT 0,
  total DECIMAL(10,2) NOT NULL DEFAULT 0,
  paid_amount DECIMAL(10,2) NULL,
  change_amount DECIMAL(10,2) NULL,
  opened_at DATETIME2 NOT NULL,
  closed_at DATETIME2 NULL
);

CREATE TABLE order_items (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  order_id BIGINT NOT NULL FOREIGN KEY REFERENCES orders(id) ON DELETE CASCADE,
  menu_item_id BIGINT NOT NULL FOREIGN KEY REFERENCES menu_items(id),
  name NVARCHAR(160) NOT NULL,
  unit_price DECIMAL(10,2) NOT NULL,
  quantity INT NOT NULL,
  discount DECIMAL(10,2) NOT NULL DEFAULT 0,
  vat_rate DECIMAL(5,2) NOT NULL DEFAULT 0.18,
  note NVARCHAR(400) NOT NULL DEFAULT '',
  destination NVARCHAR(40) NOT NULL DEFAULT 'kitchen'
);

CREATE TABLE invoices (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  order_id BIGINT NOT NULL UNIQUE FOREIGN KEY REFERENCES orders(id),
  invoice_no NVARCHAR(60) NOT NULL UNIQUE,
  snapshot NVARCHAR(MAX) NOT NULL,
  created_at DATETIME2 NOT NULL
);

CREATE TABLE audit_logs (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  staff_id BIGINT NULL FOREIGN KEY REFERENCES staff(id),
  action NVARCHAR(80) NOT NULL,
  entity NVARCHAR(80) NOT NULL,
  entity_id BIGINT NULL,
  details NVARCHAR(MAX) NOT NULL,
  created_at DATETIME2 NOT NULL
);

CREATE TABLE settings (
  [key] NVARCHAR(120) NOT NULL PRIMARY KEY,
  [value] NVARCHAR(MAX) NOT NULL
);

INSERT INTO settings([key],[value]) VALUES
('restaurant_name','Restaurant POS'),
('restaurant_address','Adresa e restorantit'),
('restaurant_phone','+383 xx xxx xxx'),
('currency','EUR'),
('receipt_printer',''),
('kitchen_printer',''),
('bar_printer','');
