import { departments, examples, demoZones } from './demo.mjs';

const json = (body, status = 200, headers = {}) => Response.json(body, {
  status, headers: { 'Cache-Control': 'no-store', 'X-Content-Type-Options': 'nosniff', ...headers },
});
const fail = (status, message) => { throw Object.assign(new Error(message), { status }); };
const statement = (db, sql, ...values) => db.prepare(sql).bind(...values);
const rows = async (db, sql, ...values) => (await statement(db, sql, ...values).all()).results;
const first = (db, sql, ...values) => statement(db, sql, ...values).first();
const fold = (text) => String(text ?? '').normalize('NFD').replace(/\p{M}/gu, '').toLowerCase().trim();
const slugOf = (text) => fold(text).replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');
const clean = (value, max = 180) => String(value ?? '').trim().slice(0, max);
const stored = (value) => JSON.stringify(value);
const date = () => new Date().toISOString();
const demoMode = (env) => env.STORE_MODE !== 'live';
const html = (value) => String(value ?? '').replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const validMedia = (value) => /^\/media\/[a-z0-9.-]+$/i.test(value) || /^https:\/\/[^\s<>"']+$/i.test(value);
const productPublicFields = 'p.slug,p.category,p.title,p.subcategory,p.description,p.keywords,p.specs,p.images,p.demo,p.created';

function int(value, minimum, maximum, label) {
  const number = Number(value);
  if (value == null || value === '' || !Number.isSafeInteger(number) || number < minimum || number > maximum) fail(422, 'Invalid ' + label + '.');
  return number;
}

function productInput(raw) {
  const title = clean(raw.title);
  const slug = slugOf(raw.slug || title).slice(0, 100);
  const category = slugOf(raw.category);
  const subcategory = clean(raw.subcategory);
  const description = clean(raw.description, 4000);
  const keywords = clean(raw.keywords, 500);
  const specs = Object.fromEntries(Object.entries(raw.specs ?? {}).slice(0, 20).map(([key, value]) => [clean(key, 65), clean(value)]));
  const images = Array.isArray(raw.images) ? [...new Set(raw.images.map(value => clean(value, 1000)).filter(Boolean))].slice(0, 10) : [];
  const variants = raw.variants ?? [];
  if (!title || !slug || !category || !subcategory || !Array.isArray(variants) || variants.length < 1 || variants.length > 30) fail(422, 'Title, category, subcategory and 1–30 variants are required.');
  if (images.some(image => !validMedia(image))) fail(422, 'Use HTTPS image URLs.');
  const supplier = {
    name: clean(raw.supplier?.name),
    url: clean(raw.supplier?.url, 850),
    sku: clean(raw.supplier?.sku),
    cost: raw.supplier?.cost === '' || raw.supplier?.cost == null ? null : int(raw.supplier.cost, 0, 100000000, 'supplier cost in cents'),
    leadTime: clean(raw.supplier?.leadTime),
  };
  if (supplier.url && !/^https:\/\//i.test(supplier.url)) fail(422, 'Use an HTTPS supplier URL.');
  if (raw.published && (!description || !images.length)) fail(422, 'A published product needs a description and at least one image.');
  const usedSkus = new Set();
  return { slug, category, title, subcategory, description, keywords, specs, images, supplier, published: !!raw.published, variants: variants.map(variant => {
    const sku = clean(variant.sku, 80).toUpperCase();
    if (!/^[A-Z0-9_./-]+$/.test(sku) || usedSkus.has(sku)) fail(422, 'Missing, invalid or duplicate SKU: ' + sku);
    usedSkus.add(sku);
    const price = int(variant.price, 1, 100000000, 'price in cents');
    const compare = int(variant.compare || 0, 0, 100000000, 'previous price in cents');
    if (compare && (compare <= price || variant.compareVerified !== true)) fail(422, 'The previous price must be verified and higher than the current price.');
    const image = clean(variant.image, 1000);
    if (image && !validMedia(image)) fail(422, 'Use HTTPS image URLs.');
    const days_min = int(variant.days_min ?? 7, 0, 365, 'minimum delivery days');
    const days_max = int(variant.days_max ?? 20, days_min, 365, 'maximum delivery days');
    const attrs = Object.fromEntries(Object.entries(variant.attrs ?? {}).slice(0, 15).map(([key, value]) => [clean(key, 65), clean(value, 80)]).filter(([key, value]) => key && value));
    return { sku, price, compare, image, days_min, days_max, attrs, label: clean(variant.label) || 'Standard', stock: int(variant.stock ?? 0, 0, 1000000, 'stock') };
  }) };
}

function productStatements(db, p, categoryName, demo, mode = 'update') {
  const search = fold([p.title, p.subcategory, categoryName, p.keywords, p.description, ...p.variants.flatMap(v => Object.values(v.attrs))].join(' '));
  const policy = mode==='insert' ? '' : mode==='seed' ? ' ON CONFLICT(slug) DO NOTHING' : ' ON CONFLICT(slug) DO UPDATE SET category=excluded.category,title=excluded.title,subcategory=excluded.subcategory,description=excluded.description,keywords=excluded.keywords,specs=excluded.specs,images=excluded.images,supplier=excluded.supplier,search=excluded.search,published=excluded.published';
  const variantPolicy = mode==='insert' ? '' : mode==='seed' ? ' ON CONFLICT(sku) DO NOTHING' : ' ON CONFLICT(sku) DO UPDATE SET label=excluded.label,image=excluded.image,attrs=excluded.attrs,price=excluded.price,compare=excluded.compare,stock=excluded.stock,days_min=excluded.days_min,days_max=excluded.days_max,active=1 WHERE variants.product=excluded.product';
  return [
    statement(db, `INSERT INTO products VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?)${policy}`, p.slug, p.category, p.title, p.subcategory, p.description, p.keywords, stored(p.specs), stored(p.images), stored(p.supplier), search, +p.published, +demo, date()),
    ...(mode==='update' ? [statement(db, 'UPDATE variants SET active=0 WHERE product=?', p.slug)] : []),
    ...p.variants.map(v => statement(db, `INSERT INTO variants VALUES (?,?,?,?,?,?,?,?,?,?,1)${variantPolicy}`, v.sku, p.slug, v.label, v.image, stored(v.attrs), v.price, v.compare, v.stock, v.days_min, v.days_max)),
  ];
}

let seeding = new WeakMap();
async function setup(db, demo) {
  if (!seeding.has(db)) {
    seeding.set(db, (async () => {
      const key = demo ? 'seed-demo' : 'seed-categories';
      if (await first(db, 'SELECT name FROM settings WHERE name=?', key)) return;
      let commands = departments.map(([slug,name,icon,image,tint], i) => statement(db, 'INSERT OR IGNORE INTO categories VALUES (?,?,?,?,?,?)', slug, name, icon, demo && image ? '/media/' + image + '.webp' : '', tint, i));
      if (demo) {
        commands.push(...examples.flatMap(([slug,category,subcategory,title,image,price,compare,stock,keywords,description,specs,variants]) => {
          const gallery = ['/media/' + image + '.webp'];
          if (slug === 'wave-headphones') gallery.push('/media/hero.webp');
          const p = productInput({ slug, category, subcategory, title, images: gallery, published: true, keywords, description, specs,
            variants: (variants ?? [{sku:'DEMO-' + slug, price, compare, stock}]).map(v => ({...v, compareVerified:true, days_min:7, days_max:20})),
          });
          return productStatements(db, p, departments.find(c => c[0] === category)[1], true, 'seed');
        }));
        commands.push(statement(db, 'INSERT OR IGNORE INTO settings VALUES (?,?)', 'demo-zones', stored(demoZones)));
      }
      await db.batch([...commands, statement(db, 'INSERT OR IGNORE INTO settings VALUES (?,?)', key, '1')]);
    })().catch(error => { seeding.delete(db); throw error; }));
  }
  await seeding.get(db);
}

const variantJSON = (v) => ({ ...v, attrs: JSON.parse(v.attrs), compareVerified: !!v.compare });
function productJSON(p, admin = false) {
  const result = { ...p, images: JSON.parse(p.images), specs: JSON.parse(p.specs) };
  if (admin) result.supplier = JSON.parse(p.supplier);
  return result;
}

async function fullProduct(db, slug, demo, admin = false) {
  const p = await first(db, `SELECT ${admin ? 'p.*' : productPublicFields} FROM products p WHERE slug=? AND demo=? ${admin ? '' : 'AND published=1'}`, slug, +demo);
  if (!p) fail(404, 'Product unavailable.');
  return { ...productJSON(p, admin), variants: (await rows(db,'SELECT sku,label,image,attrs,price,compare,stock,days_min,days_max FROM variants WHERE product=? AND active=1 ORDER BY rowid', slug)).map(variantJSON) };
}

async function catalog(db, params, demo) {
  const filters = ['p.published=1','p.demo=?','v.active=1'];
  const values = [+demo];
  function where(sql, value) { filters.push(sql); values.push(value); }
  if (params.get('category')) where('p.category=?', clean(params.get('category'),100));
  if (params.get('sub')) where('p.subcategory=?', clean(params.get('sub')));
  for (const term of fold(params.get('q')).slice(0,120).split(/\s+/).filter(Boolean).slice(0,12)) where('instr(p.search,?)>0', term);
  if (params.get('stock') === '1') filters.push('v.stock>0');
  if (params.get('deals') === '1') filters.push('v.compare>v.price');
  if (params.get('min')?.trim() && Number.isFinite(+params.get('min'))) where('v.price>=?', Math.round(+params.get('min')*100));
  if (params.get('max')?.trim() && Number.isFinite(+params.get('max'))) where('v.price<=?', Math.round(+params.get('max')*100));
  const attributes = new Map();
  for (const attr of params.getAll('attr').slice(0,10)) {
    const [key,value] = attr.split(':',2);
    if (key && value) {
      if(!attributes.has(key)) attributes.set(key,[]);
      attributes.get(key).push(clean(value,80));
    }
  }
  for(const [key,selected] of attributes) {
    filters.push('EXISTS (SELECT 1 FROM json_each(v.attrs) WHERE key=? AND value IN ('+selected.map(()=>'?').join(',')+'))');
    values.push(clean(key,65),...selected);
  }
  const page = Math.max(1,Math.min(10000,parseInt(params.get('page'),10)||1));
  const size = Math.max(1,Math.min(24,parseInt(params.get('size'),10)||12));
  const order = { low:'v.price ASC,p.created DESC',high:'v.price DESC,p.created DESC',new:'p.created DESC',deals:'(v.compare-v.price) DESC' }[params.get('sort')] || 'p.created DESC';
  const whereSQL = filters.join(' AND ');
  const from = 'FROM products p JOIN variants v ON v.product=p.slug WHERE ' + whereSQL;
  const idQuery = `SELECT p.slug,MIN(v.price) price,MAX(v.compare-v.price) saving,MAX(p.created) created ${from} GROUP BY p.slug`;
  const orderSlug = { low:'price ASC,created DESC',high:'price DESC,created DESC',deals:'saving DESC,created DESC' }[params.get('sort')] || 'created DESC';
  const total = (await first(db, 'SELECT COUNT(*) total FROM (' + idQuery + ')', ...values)).total;
  const found = await rows(db, `WITH ids AS (${idQuery} ORDER BY ${orderSlug},slug LIMIT ? OFFSET ?) SELECT ${productPublicFields},v.price,v.compare,v.stock,v.sku,v.image AS variant_image,ids.price AS sort_price FROM ids JOIN products p ON p.slug=ids.slug JOIN variants v ON v.product=p.slug WHERE ${whereSQL} ORDER BY CASE WHEN v.stock>0 THEN 0 ELSE 1 END,${order},v.sku`, ...values, size,(page-1)*size,...values);
  const map = new Map();
  for (const row of found) if (!map.has(row.slug)) map.set(row.slug, productJSON(row));
  const products = [...map.values()];
  if (params.get('sort') === 'low') products.sort((a,b)=>a.sort_price-b.sort_price);
  if (params.get('sort') === 'high') products.sort((a,b)=>b.sort_price-a.sort_price);
  const category = clean(params.get('category'),100);
  const facets = category ? await rows(db,`SELECT DISTINCT p.subcategory,j.key,j.value FROM products p JOIN variants v ON v.product=p.slug AND v.active=1 LEFT JOIN json_each(v.attrs) j WHERE p.category=? AND p.published=1 AND p.demo=? ORDER BY p.subcategory,j.key,j.value LIMIT 180`,category,+demo) : [];
  return { products, total, page, size, facets };
}

async function zonesFor(db, demo) {
  const record = await first(db, 'SELECT value FROM settings WHERE name=?', demo ? 'demo-zones' : 'zones');
  return record ? JSON.parse(record.value) : [];
}

async function quote(db, raw, demo) {
  if (!Array.isArray(raw.items) || !raw.items.length || raw.items.length > 30) fail(422,'Add at least one product to the cart.');
  const items = [];
  const used = new Set();
  for (const line of raw.items) {
    const sku = clean(line.sku,80).toUpperCase();
    if (used.has(sku)) fail(422,'Duplicate cart line.');
    used.add(sku);
    const quantity = int(line.quantity,1,99,'quantity');
    const v = await first(db,'SELECT v.sku,v.label,v.price,v.stock,v.days_min,v.days_max,v.image,p.images,p.title,p.slug FROM variants v JOIN products p ON p.slug=v.product WHERE v.active=1 AND p.published=1 AND p.demo=? AND v.sku=?',+demo,sku);
    if (!v || v.stock < quantity) fail(409, (v?.title || sku) + ' has insufficient stock.');
    if (line.expectedPrice != null && v.price !== line.expectedPrice) fail(409, v.title + ' has a new price. Review the cart.');
    items.push({ ...v, image: v.image || JSON.parse(v.images)[0], images:undefined, quantity });
  }
  const subtotal = items.reduce((sum,line)=>sum+line.price*line.quantity,0);
  const zone = (await zonesFor(db,demo)).find(value=>value.country===raw.country);
  const shipping = zone?.shipping ?? null;
  for (const item of items) {
    item.days_min += zone?.days ?? 0;
    item.days_max += zone?.days ?? 0;
  }
  return { items, subtotal, shipping, total: shipping === null ? null : subtotal + shipping, methods: zone?.cod ? ['cod'] : [] };
}

async function createOrder(db, raw, demo) {
  const requestId = clean(raw.requestId,64);
  if (!/^[a-z0-9-]{20,64}$/i.test(requestId)) fail(422,'Missing checkout request ID.');
  const customer = { name:clean(raw.name), phone:clean(raw.phone,40), country:clean(raw.country,2), city:clean(raw.city,90), address:clean(raw.address,250) };
  if (customer.name.length<2 || !/^\+?[0-9 ()-]{7,25}$/.test(customer.phone) || customer.city.length<2 || customer.address.length<5) fail(422,'Enter a valid name, phone number, city and street address.');
  const fingerprint = stored([customer,raw.method,raw.expectedTotal,raw.items]);
  const prior = async () => {
    const old = await first(db,'SELECT number,fingerprint,total FROM orders WHERE request_id=? AND demo=?',requestId,+demo);
    if (!old) return null;
    if (old.fingerprint !== fingerprint) fail(409,'This checkout ID was already used for a different order.');
    return { number:old.number,total:old.total,demo,replayed:true };
  };
  const received = await prior();
  if (received) return received;
  const price = await quote(db,raw,demo);
  if (!price.methods.includes(raw.method)) fail(422,'No matching payment method for this destination.');
  if (price.total !== raw.expectedTotal) fail(409,'The total changed. Review the updated checkout.');
  const number = 'IS-' + crypto.randomUUID().slice(0,8).toUpperCase();
  try {
    await db.batch([
      statement(db,'INSERT INTO orders VALUES (?,?,?,?,?,?,?,?,?,?,?,?)',number,requestId,fingerprint,'new',stored(customer),stored(price.items),price.subtotal,price.shipping,price.total,raw.method,date(),+demo),
      ...price.items.map(line=>statement(db,`UPDATE variants SET stock=CASE WHEN active=1 AND price=? AND stock>=? AND EXISTS(SELECT 1 FROM products WHERE slug=variants.product AND published=1 AND demo=?) THEN stock-? ELSE -1 END WHERE sku=?`,line.price,line.quantity,+demo,line.quantity,line.sku)),
    ]);
  } catch (error) {
    const duplicate = await prior();
    if (duplicate) return duplicate;
    if (/CHECK|constraint/i.test(String(error))) fail(409,'A price or stock level changed. Review the cart and try again.');
    throw error;
  }
  return { number,total:price.total,demo };
}

function parseCSV(source) {
  const lines = [];
  let row = [], field = '', quoted = false, closed = false, line = 1, start = 1;
  const text = source.replace(/^\uFEFF/,'').replace(/\r\n?/g,'\n');
  for (let i=0;i<=text.length;i++) {
    const char = i===text.length ? '\n' : text[i];
    if (quoted) {
      if (char==='"' && text[i+1]==='"') { field+='"'; i++; }
      else if (char==='"') { quoted=false; closed=true; }
      else field+=char;
    } else if (char===',' || char==='\n') {
      row.push(field); field=''; closed=false;
      if (char==='\n') { if (row.some(Boolean)) lines.push({line:start,row}); row=[]; start=line+1; }
    } else if (char==='"' && !field && !closed) quoted=true;
    else if (closed || char==='"') fail(422,'Invalid quotation on line '+line+'.');
    else field+=char;
    if (char==='\n') line++;
  }
  if (quoted) fail(422,'Unclosed quotation on line '+start+'.');
  return lines;
}

async function importCSV(db, csv, demo, commit) {
  const lines = parseCSV(csv);
  const header = lines.shift()?.row.map(h=>h.trim().toLowerCase()) ?? [];
  if (!['sku','title','category','subcategory','price'].every(key=>header.includes(key)) || new Set(header).size!==header.length) fail(422,'CSV needs unique headers: sku, title, category, subcategory, price.');
  if (!lines.length || lines.length>200) fail(422,'Import 1–200 rows at a time.');
  const seen = new Set(), products = new Map(), errors = [];
  for (const {line,row} of lines) {
    try {
      if (row.length !== header.length) fail(422,'Column count does not match the header.');
      const value = Object.fromEntries(header.map((key,i)=>[key,row[i].trim()]));
      const sku = value.sku.toUpperCase();
      if (seen.has(sku) || await first(db,'SELECT sku FROM variants WHERE sku=?',sku)) fail(422,'Duplicate SKU: '+ sku);
      seen.add(sku);
      const category = await first(db,'SELECT name FROM categories WHERE slug=?',slugOf(value.category));
      if (!category) fail(422,'Category does not exist: '+value.category);
      if (!/^\d{1,6}(?:\.\d{1,2})?$/.test(value.price)) fail(422,'Price must use decimal EUR, for example 12.90.');
      if (value.supplier_cost && !/^\d{1,6}(?:\.\d{1,2})?$/.test(value.supplier_cost)) fail(422,'Supplier cost must use decimal EUR.');
      const slug = slugOf(value.slug || value.title);
      if (await first(db,'SELECT slug FROM products WHERE slug=?',slug)) fail(422,'Product already exists: '+slug);
      const p = productInput({ ...value, slug, published:false, images:value.image?[value.image]:[],
        supplier:{name:value.supplier,url:value.supplier_url,sku:value.supplier_sku,cost:value.supplier_cost ? Math.round(Number(value.supplier_cost)*100) : null,leadTime:value.supplier_lead_time},
        variants:[{sku,label:value.variant,price:Math.round(Number(value.price)*100),stock:value.stock||0,image:value.variant_image,days_min:value.days_min||7,days_max:value.days_max||20,attrs:value.attribute&&value.attribute_value?{[value.attribute]:value.attribute_value}:{}}] });
      const old = products.get(slug);
      if (old && (old.p.title!==p.title || old.p.category!==p.category || old.p.variants.length>=30)) fail(422,'Rows for the same product must share title and category and have at most 30 variants.');
      if (old) old.p.variants.push(...p.variants);
      else products.set(slug,{p,category:category.name});
    } catch (error) {
      if (!error.status) throw error;
      errors.push({line,message:error.message});
    }
  }
  if (commit && !errors.length) {
    const commands = [...products.values()].flatMap(({p,category})=>productStatements(db,p,category,demo,'insert'));
    await db.batch(commands);
  }
  return { rows:lines.length,products:products.size,errors,imported:commit&&!errors.length?products.size:0 };
}

async function digest(value) {
  const hash = await crypto.subtle.digest('SHA-256',new TextEncoder().encode(value));
  return [...new Uint8Array(hash)].map(x=>x.toString(16).padStart(2,'0')).join('');
}
async function token(secret, expires) {
  const key = await crypto.subtle.importKey('raw',new TextEncoder().encode(secret),{name:'HMAC',hash:'SHA-256'},false,['sign']);
  const sign = new Uint8Array(await crypto.subtle.sign('HMAC',key,new TextEncoder().encode(String(expires))));
  return expires+'.'+[...sign].map(x=>x.toString(16).padStart(2,'0')).join('');
}
function equal(a,b) {
  if (a.length!==b.length) return false;
  let diff=0;
  for(let i=0;i<a.length;i++) diff|=a.charCodeAt(i)^b.charCodeAt(i);
  return diff===0;
}
async function isAdmin(request, env) {
  if (!env.LOCAL_PREVIEW && env.STORE_MODE !== 'live' && request.headers.get('oai-authenticated-user-id') &&
      request.headers.get('oai-authenticated-user-email')?.toLowerCase() === (env.ADMIN_EMAIL || 'demo8@example.invalid').toLowerCase()) return true;
  if (!env.ADMIN_SECRET) return false;
  const value = request.headers.get('Cookie')?.match(/(?:^|; )is_admin=([^;]+)/)?.[1] || '';
  const expires = Number(value.split('.')[0]);
  return expires>Date.now() && equal(value,await token(env.ADMIN_SECRET,expires));
}

async function body(request) {
  const value = await request.text();
  if (value.length>300000) fail(413,'Request too large.');
  try { return JSON.parse(value); } catch { fail(400,'Invalid request data.'); }
}

async function api(request, env, url) {
  const { DB:db } = env;
  const demo = demoMode(env);
  const path = url.pathname;
  const get = request.method === 'GET';
  const post = request.method === 'POST';
  if (post && (request.headers.get('origin') && request.headers.get('origin') !== url.origin || !request.headers.get('content-type')?.startsWith('application/json'))) fail(403,'Invalid request origin or format.');
  if (demo && !env.LOCAL_PREVIEW && !request.headers.get('oai-authenticated-user-id')) fail(401,'Sign in to view the private preview.');
  await setup(db,demo);
  if (path==='/api/config' && get) return json({ categories:await rows(db,'SELECT * FROM categories ORDER BY rank,name'),zones:(await zonesFor(db,demo)).map(z=>({country:z.country,name:z.name})),demo });
  if (path==='/api/catalog' && get) return json(await catalog(db,url.searchParams,demo));
  if (path.startsWith('/api/product/') && get) return json(await fullProduct(db,path.split('/').at(-1),demo));
  if (path==='/api/quote' && post) return json(await quote(db,await body(request),demo));
  if (path==='/api/order' && post) return json(await createOrder(db,await body(request),demo),201);
  if (path==='/api/admin/session' && get) return json({ signedIn:await isAdmin(request,env) });
  if (path==='/api/admin/login' && post) {
    const {password} = await body(request);
    if (!env.ADMIN_SECRET || !env.ADMIN_PASSWORD || !equal(await digest(clean(password,250)),await digest(env.ADMIN_PASSWORD))) fail(401,'Incorrect password.');
    const cookie = await token(env.ADMIN_SECRET,Date.now()+28800000);
    return json({signedIn:true},200,{'Set-Cookie':'is_admin='+cookie+'; HttpOnly; SameSite=Strict; Path=/; Max-Age=28800'+(env.LOCAL_PREVIEW?'':'; Secure')});
  }
  if (path==='/api/admin/logout' && post) return json({},200,{'Set-Cookie':'is_admin=; HttpOnly; SameSite=Strict; Path=/; Max-Age=0'+(env.LOCAL_PREVIEW?'':'; Secure')});
  if (path.startsWith('/api/admin/')) {
    if (!await isAdmin(request,env)) fail(401,'Sign in to open the admin panel.');
    if (path==='/api/admin/products' && get) return json(await rows(db,'SELECT slug,title,category,published,created FROM products WHERE demo=? ORDER BY created DESC,slug LIMIT 200 OFFSET ?',+demo,(Math.max(1,parseInt(url.searchParams.get('page'),10)||1)-1)*200));
    if (path.startsWith('/api/admin/product/') && get) return json(await fullProduct(db,path.split('/').at(-1),demo,true));
    if (path==='/api/admin/product' && post) {
      const p=productInput(await body(request));
      const category=await first(db,'SELECT name FROM categories WHERE slug=?',p.category);
      if(!category) fail(422,'Select an existing category.');
      const existing=await first(db,'SELECT demo FROM products WHERE slug=?',p.slug);
      if(existing && existing.demo!==+demo) fail(409,'This slug belongs to another catalog.');
      for(const v of p.variants) {
        const match=await first(db,'SELECT product FROM variants WHERE sku=?',v.sku);
        if(match && match.product!==p.slug) fail(409,'Duplicate SKU: '+v.sku);
      }
      await db.batch(productStatements(db,p,category.name,demo));
      return json({slug:p.slug});
    }
    if (path==='/api/admin/categories' && post) {
      const raw=await body(request), name=clean(raw.name), slug=slugOf(raw.slug||name).slice(0,100), image=clean(raw.image,1000);
      if (!name || !slug || (image&&!validMedia(image))) fail(422,'Enter a category name and a valid image URL.');
      const rank=int(raw.rank??20,0,999,'position');
      await statement(db,'INSERT INTO categories VALUES (?,?,?,?,?,?) ON CONFLICT(slug) DO UPDATE SET name=excluded.name,image=excluded.image,rank=excluded.rank',slug,name,'Grid2X2',image,'#eee9fa',rank).run();
      return json({slug});
    }
    if (path==='/api/admin/import' && post) {
      const raw=await body(request);
      return json(await importCSV(db,String(raw.csv??''),demo,raw.commit===true));
    }
    if (path==='/api/admin/orders' && get) return json((await rows(db,'SELECT number,status,customer,items,subtotal,shipping,total,method,created FROM orders WHERE demo=? ORDER BY created DESC LIMIT 100',+demo)).map(o=>({...o,customer:JSON.parse(o.customer),items:JSON.parse(o.items)})));
    if (path==='/api/admin/order-status' && post) {
      const raw=await body(request), status=clean(raw.status,24);
      if (!['new','confirmed','shipped','delivered','cancelled'].includes(status)) fail(422,'Invalid order status.');
      if (!await first(db,'SELECT number FROM orders WHERE number=? AND demo=?',clean(raw.number,30),+demo)) fail(404,'Order unavailable.');
      await statement(db,'UPDATE orders SET status=? WHERE number=? AND demo=?',status,raw.number,+demo).run();
      return json({status});
    }
    if (path==='/api/admin/shipping' && get) return json(await zonesFor(db,demo));
    if (path==='/api/admin/shipping' && post) {
      const raw=await body(request);
      if(!Array.isArray(raw.zones)||raw.zones.length>100) fail(422,'Provide up to 100 shipping zones.');
      const codes=new Set(), zones=raw.zones.map(z=>{
        const country=clean(z.country,3).toUpperCase(),name=clean(z.name,60);
        if(!/^[A-Z]{2}$/.test(country)||!name||codes.has(country)) fail(422,'Use unique two-letter country codes and country names.');
        codes.add(country);
        return {country,name,shipping:int(z.shipping,0,1000000,'shipping in cents'), days:int(z.days??0,0,120,'zone delivery days'),cod:z.cod===true};
      });
      await statement(db,'INSERT INTO settings VALUES (?,?) ON CONFLICT(name) DO UPDATE SET value=excluded.value',demo?'demo-zones':'zones',stored(zones)).run();
      return json(zones);
    }
  }
  fail(404,'Page or action not found.');
}

export default {
  async fetch(request,env,ctx,assetLoader = typeof bundledAsset === 'function' ? bundledAsset : null) {
    const url=new URL(request.url);
    try {
      if(url.pathname.startsWith('/api/')) return await api(request,env,url);
      if(!assetLoader) return new Response('Assets unavailable.',{status:503});
      const direct=assetLoader(url.pathname);
      if(direct && url.pathname!=='/index.html') return direct;
      if(url.pathname.startsWith('/media/')||/\.[a-z]+$/i.test(url.pathname)) return new Response('Not found.',{status:404});
      let template=await assetLoader('/index.html').text();
      let status=200, title='', description='';
      if (url.pathname.startsWith('/product/')) {
        const demo=demoMode(env);
        if (demo && !env.LOCAL_PREVIEW && !request.headers.get('oai-authenticated-user-id')) fail(401,'Sign in.');
        await setup(env.DB,demo);
        try {
          const product=await fullProduct(env.DB,url.pathname.split('/').at(-1),demo);
          title=product.title; description=product.description;
        } catch(error) { if(error.status!==404) throw error; status=404; title='Product unavailable'; }
      }
      if (url.pathname==='/catalog' && url.searchParams.get('category')) {
        await setup(env.DB,demoMode(env));
        const category=await first(env.DB,'SELECT name FROM categories WHERE slug=?',clean(url.searchParams.get('category')));
        if(category) title=category.name;
        else status=404;
      }
      if(title) template=template.replace(/<title>[^<]+<\/title>/, '<title>'+html(title)+' | Iron Shark Market</title>');
      if(description) template=template.replace(/(<meta name="description" content=")[^"]+/, (_,start)=>start+html(description));
      if(url.pathname!=='/') template=template.replace(/(<main[^>]+>)[\s\S]*?(<\/main>)/,(_,open,close)=>open+
        '<section class="page-section">'+(title?'<h1 class="page-title">'+html(title)+'</h1>':'')+(description?'<p>'+html(description)+'</p>':'')+'</section>'+close);
      const canonical = new URL(url.pathname,url.origin);
      if(url.pathname==='/catalog'&&url.searchParams.get('category')) canonical.searchParams.set('category',url.searchParams.get('category'));
      template=template.replace('</head>','<link rel="canonical" href="'+html(canonical.href)+'"></head>');
      if(!demoMode(env)&&(['/','/catalog'].includes(url.pathname) || url.pathname.startsWith('/product/'))) {
        template=template.replace(/<meta name="robots" content="noindex,nofollow">/,'');
      }
      return new Response(template,{status,headers:{'Content-Type':'text/html; charset=utf-8','X-Content-Type-Options':'nosniff'}});
    } catch(error) {
      if(!error.status) console.error(error.message);
      return json({error:error.status?error.message:'Temporary server error. Please try again.'},error.status||500);
    }
  },
};
