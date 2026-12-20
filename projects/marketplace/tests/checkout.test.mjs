import { DatabaseSync } from 'node:sqlite';
import assert from 'node:assert/strict';
import test from 'node:test';
import worker from '../worker.mjs';
import { migrate, sqliteBinding } from '../local.mjs';

const sku='DEMO-H1-BLACK';
function shop() {
  const sqlite=new DatabaseSync(':memory:');
  migrate(sqlite);
  const password=crypto.randomUUID(), env={DB:sqliteBinding(sqlite),LOCAL_PREVIEW:'1',ADMIN_PASSWORD:password,ADMIN_SECRET:crypto.randomUUID()};
  let cookie='';
  async function call(path,data) {
    const request=new Request('http://127.0.0.1/api/'+path,{
      headers:{Cookie:cookie,'Content-Type':'application/json'},
      ...(data===undefined?{}:{method:'POST',body:JSON.stringify(data)}),
    });
    const r=await worker.fetch(request,env);
    if(r.headers.has('Set-Cookie')) cookie=r.headers.get('Set-Cookie').split(';')[0];
    return {status:r.status,data:await r.json()};
  }
  return {sqlite,call,login:()=>call('admin/login',{password})};
}

test('accent-insensitive search, category facets, blank-price filters and pagination',async()=>{
  const s=shop();
  const res=await s.call('catalog?category=beauty&q=buzekuq&attr=Shade%3ARosewood&min=&max=&stock=1');
  assert.equal(res.status,200);
  assert.equal(res.data.products[0].slug,'soft-matte-lipstick');
  assert.equal(res.data.facets[0].key,'Shade');
  assert.equal((await s.call('catalog?size=2&page=2')).data.products.length,2);
  assert.equal((await s.call('catalog?q=shtepi')).data.total,0);
  assert.equal((await s.call('catalog?q=kuzhin%C3%AB')).data.total,2);
});

test('backend quotes the real variant, rejects wrong totals and stock, and stores one order',async()=>{
  const s=shop();
  const p=(await s.call('product/wave-headphones')).data;
  assert.equal(p.variants[1].image,'/media/hero.webp');
  assert.equal(p.variants[1].stock,0);
  assert.equal(p.variants[1].price,7990);
  assert.equal('supplier' in p,false);
  const items=[{sku,quantity:1,expectedPrice:6990}];
  const q=(await s.call('quote',{country:'XK',items})).data;
  assert.equal(q.total,7290);
  assert.deepEqual([q.items[0].days_min,q.items[0].days_max],[9,22]);
  const base={country:'XK',city:'Pristina',name:'Demo Buyer',phone:'000000000',address:'Demo Street 10',method:'cod',items,requestId:crypto.randomUUID()};
  assert.equal((await s.call('order',{...base,expectedTotal:1})).status,409);
  assert.equal((await s.call('order',{...base,items:[{sku:'DEMO-H1-STUDIO',quantity:1}],expectedTotal:8290})).status,409);
  const [order,retry]=await Promise.all([s.call('order',{...base,expectedTotal:q.total}),s.call('order',{...base,expectedTotal:q.total})]);
  assert.equal(order.status,201);
  assert.equal(retry.data.number,order.data.number);
  assert.equal(s.sqlite.prepare('SELECT count(*) count FROM orders').get().count,1);
  assert.equal(s.sqlite.prepare('SELECT stock FROM variants WHERE sku=?').get(sku).stock,17);
  assert.equal((await s.call('admin/orders')).status,401);
  await s.login();
  const admin=await s.call('admin/orders');
  assert.equal(admin.data[0].number,order.data.number);
  assert.equal((await s.call('admin/order-status',{number:order.data.number,status:'shipped'})).data.status,'shipped');
});

test('valid CSV is imported as draft; duplicate SKU returns row error without writing anything',async()=>{
  const s=shop();
  await s.login();
  const header='sku,title,category,subcategory,price,supplier,supplier_cost';
  const good='CSV-01,"Sample, One",tools,Parts,15.50,Test supplier,10.00';
  const bad='DEMO-H1-BLACK,Duplicate,tools,Parts,5.00,Test supplier,1.00';
  const first=await s.call('admin/import',{csv:[header,good,bad].join('\n'),commit:true});
  assert.equal(first.data.errors[0].line,3);
  assert.equal(first.data.imported,0);
  assert.equal((await s.call('admin/import',{csv:[header,good].join('\n'),commit:true})).data.imported,1);
  assert.equal((await s.call('product/sample-one')).status,404);
  assert.equal((await s.call('admin/product/sample-one')).data.supplier.cost,1000);
});

test('real catalog mode excludes demo products and has no unconfigured shipping',async()=>{
  const s=shop();
  await s.call('config');
  const env={DB:sqliteBinding(s.sqlite),LOCAL_PREVIEW:'1',STORE_MODE:'live'};
  const catalog=await worker.fetch(new Request('http://localhost/api/catalog'),env);
  const settings=await worker.fetch(new Request('http://localhost/api/config'),env);
  assert.equal((await catalog.json()).total,0);
  assert.deepEqual((await settings.json()).zones,[]);
});
