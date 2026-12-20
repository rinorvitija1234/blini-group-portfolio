import { languages, translate } from './strings.mjs';

const main = document.querySelector('#main');
const footer = document.querySelector('#footer');
const search = document.querySelector('#query');
const suggestions = document.querySelector('#suggestions');
const toggle = document.querySelector('#category-toggle');
const categoryMenu = document.querySelector('#category-menu');
const homeTemplate = main.innerHTML;
const storage = {
  get(key,fallback){ try { return JSON.parse(localStorage.getItem('iron-market-'+key)) ?? fallback; } catch { return fallback; } },
  set(key,value){ try { localStorage.setItem('iron-market-'+key,JSON.stringify(value)); } catch {} },
};
let lang = storage.get('language','en');
if (!Object.hasOwn(languages,lang)) lang='en';
let cart = storage.get('cart',[]);
let saved = storage.get('saved',[]);
let config, routeRun=0;
let toastTimer;
const params=()=>new URLSearchParams(location.search);
const icon=(name,css='')=>`<svg class="icon ${css}" aria-hidden="true"><use href="/media/icons.svg#${name}"></use></svg>`;
const x=(value)=>String(value??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const t=(value)=>translate(value,lang);
const money=(cents)=>new Intl.NumberFormat(lang==='sq'?'sq-AL':lang,{style:'currency',currency:'EUR'}).format(cents/100);
const picture=(src,alt='',attrs='')=>src?`<img src="${x(src)}" alt="${x(alt)}" width="362" height="362" loading="lazy" ${attrs}>`:icon('Package');
const catUrl=slug=>'/catalog?category='+encodeURIComponent(slug);
const itemUrl=slug=>'/product/'+encodeURIComponent(slug);
const categoryName=slug=>t(config?.categories.find(c=>c.slug===slug)?.name || slug);
const button=(label,url,css='')=>`<a class="button ${css}" href="${url}">${x(t(label))}</a>`;
const supportLink='/help/contact';
const flag=(label,css='')=>`<span class="flag ${css}">${x(t(label))}</span>`;
const path=(...labels)=>`<nav class="breadcrumb" aria-label="Breadcrumb"><a href="/">${t('Home')}</a>${labels.map(label=>icon('ChevronRight')+'<span>'+x(label)+'</span>').join('')}</nav>`;
const block=(title,body)=>`<section class="page-section">${path(title)}<h1 class="page-title">${x(title)}</h1>${body}</section>`;
const empty=(title,description='',action='Browse catalog',url='/catalog')=>`<div class="empty"><h2>${x(t(title))}</h2>${description?`<p>${x(t(description))}</p>`:''}${button(action,url)}</div>`;
const section=(title,body,link)=>`<section class="section-block"><div class="section-head"><h2>${t(title)}</h2>${link?`<a href="${link}">${t('View all')}</a>`:''}</div>${body}</section>`;

async function api(path,data,options={}) {
  const response=await fetch('/api/'+path,{
    ...options,
    ...(data===undefined?{}:{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(data)}),
  });
  const result=await response.json();
  if(!response.ok) throw Object.assign(new Error(result.error||'Request failed.'),{status:response.status});
  return result;
}

function say(message) {
  const toast=document.querySelector('#toast');
  toast.textContent=t(message);
  toast.classList.add('visible');
  clearTimeout(toastTimer);
  toastTimer=setTimeout(()=>toast.classList.remove('visible'),2200);
}
function refreshCart(){
  document.querySelector('#cart-count').textContent=cart.reduce((sum,v)=>sum+v.quantity,0);
  storage.set('cart',cart);
}
function add(product,v){
  const line=cart.find(item=>item.sku===v.sku);
  if(cart.length>=30&&!line || (line?.quantity||0)>=Math.min(v.stock,99)) return say('Out of stock');
  if(line) Object.assign(line,{quantity:line.quantity+1,price:v.price,stock:v.stock});
  else cart.push({slug:product.slug,title:product.title,sku:v.sku,label:v.label,price:v.price,stock:v.stock,quantity:1,image:v.image||product.images[0]});
  refreshCart();
  say('Added to cart');
}
function favorite(slug,css='') {
  return `<button class="favorite ${css}" type="button" data-save="${x(slug)}" aria-label="${t('Save product')}" aria-pressed="${saved.includes(slug)}">${icon('Heart')}</button>`;
}
function card(p) {
  const href=itemUrl(p.slug);
  const discount=p.compare>p.price?Math.round(100*(p.compare-p.price)/p.compare):0;
  return `<article class="product-card">
    <a class="product-image" href="${href}" aria-label="${x(p.title)}">${picture(p.variant_image||p.images[0],p.title)}</a>
    <div class="product-badges">${discount?flag('-'+discount+'%','sale'):''}${!p.stock?flag('Out of stock'):''}</div>
    ${favorite(p.slug,'card-favorite')}
    <div class="product-body"><span class="product-category">${x(categoryName(p.category))}${p.demo?' · '+t('Demo product'):''}</span>
    <a href="${href}" class="product-name">${x(t(p.title))}</a>
    <p class="price">${money(p.price)}${p.compare>p.price?` <del>${money(p.compare)}</del>`:''}</p>
    <a class="button secondary card-buy" href="${href}">${t('Details')}</a></div>
  </article>`;
}
const grid=products=>`<div class="product-grid">${products.map(card).join('')}</div>`;
function renderDepartments() {
  const links=config.categories.map(c=>`<a href="${catUrl(c.slug)}">${icon(x(c.icon))}<span>${x(t(c.name))}</span>${icon('ChevronRight','next')}</a>`).join('');
  categoryMenu.innerHTML=`<a href="/catalog">${icon('Grid2X2')}${t('All products')}</a>`+links;
  const side=main.querySelector('.department-list');
  if(side) side.innerHTML=links;
}
function localize() {
  document.documentElement.lang=lang;
  document.querySelector('#language').value=lang;
  document.querySelectorAll('[data-copy]').forEach(el=>{el.textContent=t(el.dataset.copy);});
  search.placeholder=t('Search across all departments…');
  document.querySelector('#search button').setAttribute('aria-label',t('Search'));
  for(const a of document.querySelectorAll('.header-actions a')) a.setAttribute('aria-label',a.querySelector('span').textContent);
}
function renderFooter() {
  const brand=document.querySelector('.masthead .brand').outerHTML;
  footer.innerHTML=`<div class="wrap footer-grid"><div>${brand}<p>${t('Electronics, beauty, home and more.')}</p></div><div><h2>${t('Catalog')}</h2><div class="footer-links"><a href="/catalog">${t('All products')}</a><a href="/catalog?deals=1">${t('Deals')}</a><a href="/catalog?sort=new">${t('New arrivals')}</a></div></div><div><h2>${t('Help')}</h2><div class="footer-links">${[['Contact','contact'],['Delivery','delivery'],['Returns','returns'],['Privacy','privacy']].map(([label,href])=>`<a href="/help/${href}">${t(label)}</a>`).join('')}</div></div></div><div class="wrap footer-bottom"><span>© ${new Date().getFullYear()} Iron Shark Market</span><a href="/admin">${t('Store administration')}</a></div>`;
}
async function homeView() {
  const [deals,newest]=await Promise.all([api('catalog?size=4&deals=1&sort=deals'),api('catalog?size=4&sort=new')]);
  const tiles=config.categories.map(c=>`<a class="category-tile" href="${catUrl(c.slug)}"><span class="tile-image" style="--tile:${/^#[a-f0-9]{6}$/i.test(c.tint)?c.tint:'#eee9fa'}">${c.image?picture(c.image):icon(x(c.icon))}</span><span class="category-name">${x(t(c.name))}</span></a>`).join('');
  const services=`<div class="services"><a href="/help/delivery">${icon('Truck')}${t('Delivery information')}</a><a href="/account">${icon('PackageCheck')}${t('Guest checkout')}</a><a href="${supportLink}">${icon('MessagesSquare')}${t('Contact support')}</a></div>`;
  const collections=`<div class="collection-grid">${[['beauty','Makeup essentials'],['home','For your kitchen']].map(([slug,title])=>{
    const c=config.categories.find(v=>v.slug===slug);
    return c?`<a class="collection-promo" href="${catUrl(slug)}"><div><h3>${t(title)}</h3><span>${t('Browse collection')}</span></div>${picture(c.image)}</a>`:'';
  }).join('')}</div>`;
  return homeTemplate+services+section('Shop by category','<div class="category-tiles">'+tiles+'</div>','/catalog')
    +(deals.products.length?section('Featured deals',grid(deals.products),'/catalog?deals=1'):'')
    +section('Selected collections',collections)
    +(newest.products.length?section('New arrivals',grid(newest.products),'/catalog?sort=new'):'');
}
const selected=(a,b)=>a===b?' selected':'';
const checked=valid=>valid?' checked':'';
const input=(name,label,value='',type='text',attrs='')=>`<label class="field">${x(t(label))}<input name="${name}" type="${type}" value="${x(value)}" ${attrs}></label>`;
function queryWith(query,delta) {
  const merged=new URLSearchParams(query);
  for (const [key,value] of Object.entries(delta)) {
    if(value) merged.set(key,value);
    else merged.delete(key);
  }
  return '/catalog'+(merged.size?'?'+merged:'');
}
async function catalogView() {
  const q=params();
  const data=await api('catalog?'+q);
  const cat=q.get('category');
  const label=cat?categoryName(cat):q.get('deals')==='1'?t('Deals'):t('Catalog');
  const facets=new Map(), subcategories=new Set();
  for(const f of data.facets){
    subcategories.add(f.subcategory);
    if(f.key&&f.value) {
      if(!facets.has(f.key)) facets.set(f.key,new Set());
      facets.get(f.key).add(f.value);
    }
  }
  const fieldset=(name,body)=>`<fieldset><legend>${t(name)}</legend>${body}</fieldset>`;
  const check=(name,value,text)=>`<label class="option"><input type="checkbox" name="${name}" value="${x(value)}"${checked(q.getAll(name).includes(value))}> ${x(t(text))}</label>`;
  const filters=`<form class="panel filters" id="filters" action="/catalog"><h2>${t('Filters')}</h2>
    ${q.get('q')?`<input type="hidden" name="q" value="${x(q.get('q'))}">`:''}
    ${fieldset('Category',`<label class="field"><span class="sr">${t('Category')}</span><select name="category" id="filter-category"><option value="">${t('All categories')}</option>${config.categories.map(c=>`<option value="${x(c.slug)}"${selected(c.slug,cat)}>${x(t(c.name))}</option>`).join('')}</select></label>`)}
    ${subcategories.size?fieldset('Subcategory',`<label class="field"><span class="sr">${t('Subcategory')}</span><select name="sub"><option value="">${t('All products')}</option>${[...subcategories].map(v=>`<option value="${x(v)}"${selected(v,q.get('sub'))}>${x(t(v))}</option>`).join('')}</select></label>`):''}
    ${fieldset('Price',`<div class="fields">${input('min','Minimum EUR',q.get('min'),'number','min="0" step="0.01"')}${input('max','Maximum EUR',q.get('max'),'number','min="0" step="0.01"')}</div>`)}
    ${fieldset('Availability',check('stock','1','In stock only')+check('deals','1','Deals only'))}
    ${[...facets].map(([key,values])=>fieldset(x(key),[...values].map(value=>check('attr',key+':'+value,value)).join(''))).join('')}
    ${q.get('sort')?`<input name="sort" type="hidden" value="${x(q.get('sort'))}">`:''}
    <div class="fields"><button class="button" type="submit">${t('Apply filters')}</button><a href="${cat?catUrl(cat):'/catalog'}">${t('Reset filters')}</a></div></form>`;
  const sort=`<label>${t('Sort')} <select id="sort">${[['new','New arrivals'],['low','Price: low to high'],['high','Price: high to low'],['deals','Deals']].map(([key,name])=>`<option value="${key}"${selected(key,q.get('sort'))}>${t(name)}</option>`).join('')}</select></label>`;
  const count=Math.ceil(data.total/data.size);
  const pageBar=count>1?`<div class="pagination">${data.page>1?button('Previous',queryWith(q,{page:data.page-1}),'secondary'):''}<span class="button secondary" aria-current="page">${data.page} / ${count}</span>${data.page<count?button('Next',queryWith(q,{page:data.page+1}),'secondary'):''}</div>`:'';
  return block(label,`<div class="layout"><button type="button" class="button secondary mobile-filters" aria-expanded="false" aria-controls="filters" id="filter-toggle">${icon('SlidersHorizontal')} ${t('Filters')}</button>${filters}<div><div class="toolbar"><span>${data.total} ${t('Results')}${q.get('q')?' · '+x(q.get('q')):''}</span>${sort}</div>${data.products.length?grid(data.products):empty('No products found','Try another search or clear the filters.','Reset filters',cat?catUrl(cat):'/catalog')}${pageBar}</div></div>`);
}
async function productView(slug) {
  const p=await api('product/'+encodeURIComponent(slug));
  let v=p.variants.find(variant=>variant.sku===params().get('variant'))||p.variants.find(item=>item.stock)||p.variants[0];
  let image=v.image||p.images[0];
  const render=()=>{
    const gallery=[...new Set([...p.images,...p.variants.map(v=>v.image)].filter(Boolean))];
    return `<section class="page-section">${path(categoryName(p.category),t(p.title))}<div class="detail-grid">
      <div class="panel"><div class="gallery-stage">${image?picture(image,p.title,'fetchpriority="high"'):t('No photos available')}</div>
      <div class="thumbnails">${gallery.map((url,i)=>`<button type="button" data-photo="${x(url)}" aria-label="${t('Photo')} ${i+1}" aria-pressed="${url===image}">${picture(url)}</button>`).join('')}</div></div>
      <div class="panel detail-info"><p class="count-note">${x(categoryName(p.category))} ${p.demo?'· '+t('Demo product'):''}</p><h1>${x(t(p.title))}</h1><div class="price">${money(v.price)}${v.compare>v.price?` <del>${money(v.compare)}</del>`:''}</div>
      <p class="stock ${v.stock?'':'out'}">${v.stock?t('In stock'):t('Out of stock')}</p>
      ${p.variants.length>1?`<div><p class="count-note">${t('Variant')}</p><div class="product-options">${p.variants.map(item=>`<button type="button" class="button secondary" data-variant="${x(item.sku)}" aria-pressed="${v.sku===item.sku}">${x(t(item.label))}</button>`).join('')}</div></div>`:''}
      <p class="notice">${icon('Truck')} ${t('Estimated delivery')}: ${v.days_min}–${v.days_max} ${t('business days')}</p>
      <div class="actions"><button type="button" class="button" data-add ${v.stock?'':'disabled'}>${icon('ShoppingBag')}${t(v.stock?'Add to cart':'Out of stock')}</button>${favorite(p.slug)}</div>
      <details open><summary>${t('Description')}</summary><p>${x(t(p.description))}</p></details>
      <details><summary>${t('Specifications')}</summary><ul class="specs">${Object.entries({...p.specs,...v.attrs}).map(([key,value])=>`<li><span>${x(t(key))}</span><strong>${x(t(value))}</strong></li>`).join('')}</ul></details>
      <details><summary>${t('Product care and delivery')}</summary><p><a href="/help/delivery">${t('Delivery information')}</a> · <a href="/help/returns">${t('Returns')}</a></p></details></div></div></section>`;
  };
  function handle(event) {
    const element=event.target.closest('[data-add],[data-variant],[data-photo]');
    if(!element) return;
    if(element.hasAttribute('data-add')) return add(p,v);
    if(element.dataset.variant){
      v=p.variants.find(item=>item.sku===element.dataset.variant);
      image=v.image||p.images[0];
      history.replaceState(null,'',itemUrl(slug)+'?variant='+encodeURIComponent(v.sku));
    } else image=element.dataset.photo;
    main.innerHTML=render();
    const next=[...main.querySelectorAll(element.dataset.variant?'[data-variant]':'[data-photo]')].find(el=>el.getAttribute('aria-pressed')==='true');
    next?.focus({preventScroll:true});
  }
  return {markup:render(),handle};
}
const cartItems=()=>cart.map(v=>({sku:v.sku,quantity:v.quantity}));
const subtotal=()=>cart.reduce((sum,v)=>sum+v.quantity*v.price,0);
function cartView() {
  if(!cart.length) return block(t('Cart'),empty('Your cart is empty'));
  const markup=cart.map(v=>`<article class="cart-row">${picture(v.image,v.title)}<div><a href="${itemUrl(v.slug)}"><strong>${x(t(v.title))}</strong></a><span class="muted">${x(t(v.label))}</span>
    <div class="stepper"><button type="button" data-step="-1" data-sku="${x(v.sku)}" aria-label="Decrease quantity">${icon('Minus')}</button><span>${v.quantity}</span><button type="button" data-step="1" data-sku="${x(v.sku)}" aria-label="Increase quantity">${icon('Plus')}</button>
    <button type="button" data-step="0" data-sku="${x(v.sku)}" aria-label="${t('Remove')}">${icon('Trash2')}</button></div></div><strong>${money(v.price*v.quantity)}</strong></article>`).join('');
  return block(t('Cart'),`<div class="checkout-layout"><div class="panel">${markup}</div><div class="panel summary"><h2>${t('Order summary')}</h2>
    <div class="summary-line"><span>${t('Subtotal')}</span><strong>${money(subtotal())}</strong></div><p class="muted">${t('Select your country at checkout')}</p>
    ${button('Checkout','/checkout')}${button('Continue shopping','/catalog','secondary')}</div></div>`);
}
let checkoutDraft;
function checkoutView() {
  if(!cart.length) return {markup:block(t('Checkout'),empty('Your cart is empty'))};
  checkoutDraft ||= {id:crypto.randomUUID(),state:{},snapshot:''};
  const draft=checkoutDraft;
  const markup=block(t('Checkout'),`<form id="checkout-form" class="checkout-layout">
    <div class="panel fields"><h2>${t('Guest checkout')}</h2>
    ${config.demo?`<p class="notice"><strong>${t('Demo order')}.</strong> ${t('Use sample details only. No payment or shipment is made.')}</p>`:''}
    <div class="fields two">${input('name','Full name',draft.state.name,'text','required autocomplete="name" minlength="2"')}
    ${input('phone','Phone',draft.state.phone,'tel','required autocomplete="tel" minlength="7"')}
    <label class="field">${t('Country')}<select id="country" name="country" required><option value="">${t('Select a country')}</option>${config.zones.map(z=>`<option value="${x(z.country)}"${selected(z.country,draft.state.country)}>${x(z.name)}</option>`).join('')}</select></label>
    ${input('city','City or municipality',draft.state.city,'text','required autocomplete="address-level2" minlength="2"')}
    <div class="full">${input('address','Street address',draft.state.address,'text','required autocomplete="street-address" minlength="5"')}</div></div>
    <div id="payment-choice"></div><p class="inline-error" id="checkout-error" role="alert"></p></div>
    <div class="panel summary"><h2>${t('Order summary')}</h2><div id="order-summary" class="summary" aria-live="polite">
    <div class="summary-line"><span>${t('Subtotal')}</span><strong>${money(subtotal())}</strong></div></div>
    <button type="submit" class="button" disabled>${t('Place order')}</button></div>
    </form>`);
  const mount=()=>{
    const form=document.querySelector('#checkout-form');
    const summary=form.querySelector('#order-summary'), payment=form.querySelector('#payment-choice'), error=form.querySelector('#checkout-error'), submit=form.querySelector('button[type=submit]');
    let current, sequence=0, sending=false;
    async function update(){
      const sequenceId=++sequence;
      const country=form.elements.country.value;
      current=null; submit.disabled=true; payment.innerHTML=''; error.textContent='';
      if(!country) { summary.innerHTML=`<p class="muted">${t('Select a country')}</p>`; return; }
      summary.textContent=t('Loading…');
      try{
        const result=await api('quote',{items:cartItems(),country});
        if(sequenceId!==sequence) return;
        current=result;
        summary.innerHTML=result.items.map(item=>`<div><div class="summary-line"><strong>${x(t(item.title))} × ${item.quantity}</strong><span>${money(item.price*item.quantity)}</span></div><p class="muted">${x(t(item.label))} · ${item.days_min}–${item.days_max} ${t('business days')}</p></div>`).join('')
          +[['Subtotal',result.subtotal],['Delivery',result.shipping],['Total',result.total]].map(([key,value])=>`<div class="summary-line ${key==='Total'?'total':''}"><span>${t(key)}</span><strong>${value==null?'—':money(value)}</strong></div>`).join('');
        payment.innerHTML=result.methods.includes('cod')?`<label class="field">${t('Payment method')}<select name="method"><option value="cod">${t('Cash on delivery')}</option></select></label>`:`<p class="notice">${t('No payment method for this destination.')}</p>`;
        submit.disabled=!result.methods.length;
      }catch(e){ if(sequenceId===sequence){ summary.textContent='';error.textContent=e.message; } }
    }
    form.addEventListener('input',()=>{draft.state=Object.fromEntries(new FormData(form));});
    form.elements.country.addEventListener('change',update);
    form.addEventListener('submit',async event=>{
      event.preventDefault();
      if(sending||!current) return;
      sending=true;submit.disabled=true;error.textContent='';
      const payload={...Object.fromEntries(new FormData(form)),expectedTotal:current.total,items:current.items.map(({sku,quantity,price})=>({sku,quantity,expectedPrice:price}))};
      const snapshot=JSON.stringify(payload);
      if(draft.snapshot&&draft.snapshot!==snapshot) draft.id=crypto.randomUUID();
      draft.snapshot=snapshot;
      try{
        const result=await api('order',{...payload,requestId:draft.id});
        cart=[];refreshCart();
        checkoutDraft=null;
        sessionStorage.setItem('iron-order',JSON.stringify(result));
        location.assign('/confirmation');
      }catch(e){error.textContent=e.message;sending=false;submit.disabled=false;}
    });
    update();
  };
  return {markup,mount};
}
const infoText={
  'delivery':['Delivery','Your shipping options, fees and estimated delivery dates appear before you confirm the order.'],
  'returns':['Returns','Contact us with your order number for return instructions. The final returns policy is pending owner approval.'],
  'privacy':['Privacy','The private preview stores test orders and uses browser storage for your cart, language and saved products. Use sample details only.'],
  'contact':['Contact','Contact Iron Shark for product, delivery or order questions.'],
};
function policy(type) {
  const [title,body]=infoText[type]||infoText.contact;
  return block(t(title),`<div class="panel policy-page"><p>${t(body)}</p>${type==='contact'?'<p><a href="tel:000000030">000000031</a></p><p><a href="mailto:demo8@example.invalid">demo8@example.invalid</a></p>':''}</div>`);
}
async function savedView(){
  const all=await Promise.allSettled(saved.map(slug=>api('product/'+encodeURIComponent(slug))));
  const products=all.filter(result=>result.status==='fulfilled').map(({value:p})=>{
    const v=p.variants.find(item=>item.stock)||p.variants[0];
    return {...p,...v};
  });
  return block(t('Saved'),products.length?grid(products):empty('Nothing saved yet'));
}
function confirmation(){
  let order;
  try { order=JSON.parse(sessionStorage.getItem('iron-order')); } catch {}
  return block(t('Order confirmed'),order?`<div class="panel policy-page"><p>${icon('Check')} ${t('Order number')} <strong>${x(order.number)}</strong></p><p>${t('Total')}: <strong>${money(order.total)}</strong></p>${order.demo?`<p class="notice">${t('Demo order')}</p>`:''}<div>${button('Continue shopping','/catalog')}</div></div>`:empty('No products found'));
}

let pageHandler;
async function render(){
  const run=++routeRun;
  const route=location.pathname;
  localize();
  refreshCart();
  if(route!=='/') main.innerHTML=`<div class="page-section" role="status">${t('Loading…')}</div>`;
  try{
    config ||= await api('config');
    document.querySelector('.preview-label').hidden=!config.demo;
    let content;
    if(route==='/') content=await homeView();
    else if(route==='/catalog') content=await catalogView();
    else if(route.startsWith('/product/')) content=await productView(route.split('/').at(-1));
    else if(route==='/cart') content=cartView();
    else if(route==='/checkout') content=checkoutView();
    else if(route==='/saved') content=await savedView();
    else if(route==='/confirmation') content=confirmation();
    else if(route==='/account') content=block(t('Account'),empty('Shopping without an account','You can check out as a guest.'));
    else if(route.startsWith('/help/')) content=policy(route.split('/').at(-1));
    else if(route.startsWith('/admin')) content=await (await import('./admin.mjs')).adminView({api,main,x,money,config,block});
    else content=block('Page unavailable',empty('No products found'));
    if(run!==routeRun) return;
    main.innerHTML=typeof content==='string'?content:content.markup;
    pageHandler=content.handle;
    content.mount?.();
    renderDepartments();renderFooter();localize();
    const align=main.querySelector('#sort');
    align?.addEventListener('change',()=>location.assign(queryWith(params(),{sort:align.value,page:null})));
    document.querySelector('#filter-category')?.addEventListener('change',event=>location.assign(queryWith(params(),{category:event.target.value,sub:null,attr:null,page:null})));
  }catch(e){
    if(run!==routeRun) return;
    main.innerHTML=block(t(e.status===404?'Product unavailable':'Something went wrong'),`<div class="empty"><p>${x(e.message)}</p><button type="button" class="button" data-retry>${t('Try again')}</button></div>`);
  }
}
main.addEventListener('click',event=>{
  const save=event.target.closest('[data-save]');
  const step=event.target.closest('[data-step]');
  if(save){
    const slug=save.dataset.save;
    saved=saved.includes(slug)?saved.filter(v=>v!==slug):[...saved,slug];
    storage.set('saved',saved);
    if(location.pathname==='/saved') render();
    else for(const el of main.querySelectorAll('[data-save]')) if(el.dataset.save===slug) el.setAttribute('aria-pressed',String(saved.includes(slug)));
    return;
  }
  if(step){
    const item=cart.find(v=>v.sku===step.dataset.sku), amount=Number(step.dataset.step);
    if(!amount || item.quantity+amount<1) cart=cart.filter(v=>v!==item);
    else item.quantity=Math.min(item.quantity+amount,item.stock,99);
    refreshCart();main.innerHTML=cartView();return;
  }
  if(event.target.closest('#filter-toggle')){
    const open=document.querySelector('#filters').classList.toggle('expanded');
    document.querySelector('#filter-toggle').setAttribute('aria-expanded',String(open));return;
  }
  if(event.target.closest('[data-retry]')) return render();
  pageHandler?.(event);
});
document.querySelector('#language').addEventListener('change',event=>{
  lang=event.target.value;storage.set('language',lang);render();
});
function closeMenu(){categoryMenu.hidden=true;toggle.setAttribute('aria-expanded','false');}
toggle.addEventListener('click',()=>{
  categoryMenu.hidden=!categoryMenu.hidden;
  toggle.setAttribute('aria-expanded',String(!categoryMenu.hidden));
});
document.addEventListener('click',event=>{
  if(!event.target.closest('#category-menu,#category-toggle')) closeMenu();
  if(!event.target.closest('.search-wrap')) suggestions.hidden=true;
});
document.addEventListener('keydown',event=>{
  if(event.key==='Escape'){
    if(!categoryMenu.hidden) toggle.focus();
    closeMenu();suggestions.hidden=true;
  }
});
let suggestTimer, suggestRequest;
search.value=params().get('q')||'';
search.addEventListener('input',()=>{
  clearTimeout(suggestTimer);
  suggestRequest?.abort();
  const q=search.value.trim();
  if(q.length<2){suggestions.hidden=true;return;}
  suggestTimer=setTimeout(async()=>{
    const request=new AbortController();suggestRequest=request;
    try {
      const response=await api('catalog?size=5&q='+encodeURIComponent(q),undefined,{signal:request.signal});
      if(request.signal.aborted||!document.querySelector('.search-wrap').contains(document.activeElement)) return;
      suggestions.innerHTML=response.products.map(p=>`<a class="suggestion" href="${itemUrl(p.slug)}">${picture(p.images[0])}${x(t(p.title))}</a>`).join('')
        +`<a class="suggestion" href="/catalog?q=${encodeURIComponent(q)}">${t('View all')} · ${response.total} ${t('Results')}</a>`;
      suggestions.hidden=false;
    }catch { if(!request.signal.aborted) suggestions.hidden=true; }
  },130);
});
render();
