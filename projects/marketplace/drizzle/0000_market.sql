CREATE TABLE IF NOT EXISTS categories (
  slug TEXT PRIMARY KEY,
  name TEXT NOT NULL,
  icon TEXT NOT NULL,
  image TEXT NOT NULL,
  tint TEXT NOT NULL,
  rank INTEGER NOT NULL
);
--> statement-breakpoint
CREATE TABLE IF NOT EXISTS products (
  slug TEXT PRIMARY KEY,
  category TEXT NOT NULL REFERENCES categories(slug),
  title TEXT NOT NULL,
  subcategory TEXT NOT NULL,
  description TEXT NOT NULL,
  keywords TEXT NOT NULL,
  specs TEXT NOT NULL,
  images TEXT NOT NULL,
  supplier TEXT NOT NULL,
  search TEXT NOT NULL,
  published INTEGER NOT NULL DEFAULT 0,
  demo INTEGER NOT NULL DEFAULT 0,
  created TEXT NOT NULL
);
--> statement-breakpoint
CREATE INDEX IF NOT EXISTS products_catalog ON products (published, demo, category, created);
--> statement-breakpoint
CREATE TABLE IF NOT EXISTS variants (
  sku TEXT PRIMARY KEY COLLATE NOCASE,
  product TEXT NOT NULL REFERENCES products(slug),
  label TEXT NOT NULL,
  image TEXT NOT NULL,
  attrs TEXT NOT NULL,
  price INTEGER NOT NULL CHECK (price > 0),
  compare INTEGER NOT NULL DEFAULT 0 CHECK (compare = 0 OR compare > price),
  stock INTEGER NOT NULL CHECK (stock >= 0),
  days_min INTEGER NOT NULL,
  days_max INTEGER NOT NULL,
  active INTEGER NOT NULL DEFAULT 1
);
--> statement-breakpoint
CREATE INDEX IF NOT EXISTS variants_product ON variants (product, active);
--> statement-breakpoint
CREATE TABLE IF NOT EXISTS settings (name TEXT PRIMARY KEY, value TEXT NOT NULL);
--> statement-breakpoint
CREATE TABLE IF NOT EXISTS orders (
  number TEXT PRIMARY KEY,
  request_id TEXT NOT NULL UNIQUE,
  fingerprint TEXT NOT NULL,
  status TEXT NOT NULL,
  customer TEXT NOT NULL,
  items TEXT NOT NULL,
  subtotal INTEGER NOT NULL,
  shipping INTEGER NOT NULL,
  total INTEGER NOT NULL,
  method TEXT NOT NULL,
  created TEXT NOT NULL
);
