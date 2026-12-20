ALTER TABLE orders ADD COLUMN demo INTEGER NOT NULL DEFAULT 1;
--> statement-breakpoint
CREATE INDEX IF NOT EXISTS orders_catalog ON orders (demo, created);
