import { createServer } from 'node:http';
import { mkdirSync, readFileSync, readdirSync } from 'node:fs';
import { DatabaseSync } from 'node:sqlite';
import { fileURLToPath } from 'node:url';
import { resolve, sep } from 'node:path';
import { Readable } from 'node:stream';

const root = fileURLToPath(new URL('./web', import.meta.url));
export function migrate(sqlite) {
  sqlite.exec('PRAGMA foreign_keys = ON; CREATE TABLE IF NOT EXISTS local_migrations (name TEXT PRIMARY KEY);');
  const directory = new URL('./drizzle/', import.meta.url);
  for (const file of readdirSync(directory).filter(name=>name.endsWith('.sql')).sort()) {
    if (sqlite.prepare('SELECT 1 FROM local_migrations WHERE name=?').get(file)) continue;
    sqlite.exec('BEGIN IMMEDIATE');
    try {
      sqlite.exec(readFileSync(new URL(file,directory),'utf8'));
      sqlite.prepare('INSERT INTO local_migrations VALUES (?)').run(file);
      sqlite.exec('COMMIT');
    } catch (error) {
      sqlite.exec('ROLLBACK');
      throw error;
    }
  }
}

export function sqliteBinding(database) {
  return {
    prepare(sql) {
      return {
        bind(...values) {
          const statement = database.prepare(sql);
          return {
            first: async () => statement.get(...values),
            all: async () => ({ results: statement.all(...values) }),
            run: async () => statement.run(...values),
            execute: () => (statement.columns().length ? statement.all(...values) : statement.run(...values)),
          };
        },
      };
    },
    async batch(statements) {
      database.exec('BEGIN IMMEDIATE');
      try {
        const result = statements.map((statement) => statement.execute());
        database.exec('COMMIT');
        return result;
      } catch (error) {
        database.exec('ROLLBACK');
        throw error;
      }
    },
  };
}

const assets = (pathname) => {
  const path = resolve(root, '.' + pathname);
  if (!path.startsWith(root + sep)) return null;
  const mime = { html: 'text/html', mjs: 'text/javascript', css: 'text/css', png: 'image/png', webp: 'image/webp', svg: 'image/svg+xml' };
  const ext = path.split('.').at(-1);
  if (!mime[ext]) return null;
  try {
    return new Response(readFileSync(path), {
      headers: { 'Content-Type': mime[ext] + (['html', 'mjs', 'css'].includes(ext) ? '; charset=utf-8' : '') },
    });
  } catch {
    return null;
  }
};

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const dataPath = fileURLToPath(new URL('./.data', import.meta.url));
  mkdirSync(dataPath, { recursive: true });
  const sqlite = new DatabaseSync(resolve(dataPath, 'preview.sqlite'));
  sqlite.exec('PRAGMA journal_mode = WAL;');
  migrate(sqlite);
  const worker = (await import('./worker.mjs')).default;
  const port = Number(process.env.PORT || 4317);
  const env = { DB: sqliteBinding(sqlite), LOCAL_PREVIEW: '1', ADMIN_PASSWORD: process.env.ADMIN_PASSWORD, ADMIN_SECRET: process.env.ADMIN_SECRET };
  createServer(async (incoming, outgoing) => {
    try {
      const url = new URL(incoming.url, 'http://127.0.0.1:' + port);
      const request = new Request(url, { method: incoming.method, headers: incoming.headers,
        ...(incoming.method !== 'GET' && incoming.method !== 'HEAD' ? { body: Readable.toWeb(incoming), duplex: 'half' } : {}) });
      const response = await worker.fetch(request, env, null, assets);
      outgoing.writeHead(response.status, Object.fromEntries(response.headers));
      outgoing.end(incoming.method === 'HEAD' ? undefined : Buffer.from(await response.arrayBuffer()));
    } catch (error) {
      console.error(error);
      outgoing.writeHead(500);
      outgoing.end('Gabim i përkohshëm.');
    }
  }).listen(port, '127.0.0.1', () => console.log('Local: http://127.0.0.1:' + port));
}
