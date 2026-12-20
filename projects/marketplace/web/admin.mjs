const statusNames = ['new','confirmed','shipped','delivered','cancelled'];
const csvExample = 'sku,title,category,subcategory,price,stock,variant,attribute,attribute_value,description,image,supplier,supplier_url,supplier_sku,supplier_cost,supplier_lead_time,days_min,days_max\nEXAMPLE-01,Sample Headphones,electronics,Headphones,49.90,5,Graphite,Color,Graphite,Sample description,https://example.com/photo.jpg,Example Supplier,https://example.com/sample,SUP-01,21.50,7 days,7,20';

export async function adminView({api,main,x,money,config,block}) {
  const auth=await api('admin/session');
  const label=(name,caption,value='',type='text',attrs='')=>`<label class="field">${caption}<input name="${name}" type="${type}" value="${x(value)}" ${attrs}></label>`;
  const area=(name,caption,value='',attrs='')=>`<label class="field">${caption}<textarea name="${name}" spellcheck="false" ${attrs}>${x(value)}</textarea></label>`;
  const submit=(text)=>`<button type="submit" class="button">${text}</button> <span data-admin-message role="status" class="muted"></span>`;
  const serialize=(form)=>Object.fromEntries(new FormData(form));
  const message=(form,text,failed=false)=>{
    const element=form.querySelector('[data-admin-message]');
    element.textContent=text;
    element.classList.toggle('inline-error',failed);
  };
  function bind(form,action) {
    form?.addEventListener('submit',async event=>{
      event.preventDefault();
      const btn=event.submitter||form.querySelector('button[type="submit"]');
      btn.disabled=true;
      message(form,'Saving…');
      try { await action(form,btn); } catch(error){message(form,error.message,true);}
      finally { btn.disabled=false; }
    });
  }
  const select=(name,caption,choices,current)=>`<label class="field">${caption}<select name="${name}">${choices.map(([value,text])=>`<option value="${x(value)}"${value===current?' selected':''}>${x(text)}</option>`).join('')}</select></label>`;
  if(!auth.signedIn){
    return {
      markup:block('Store administration',`<form class="panel fields policy-page" id="admin-login"><h2>Admin sign in</h2>
        ${label('password','Password','','password','required autocomplete="current-password"')}
        <div>${submit('Sign in')}</div></form>`),
      mount:()=>bind(main.querySelector('#admin-login'),async form=>{
        await api('admin/login',serialize(form));location.reload();
      }),
    };
  }
  const url=new URL(location.href);
  const tab=url.searchParams.get('tab')||'products';
  const nav=`<nav class="admin-nav" aria-label="Store administration">${[['products','Products'],['categories','Categories'],['orders','Orders'],['import','CSV import'],['shipping','Shipping & payments']].map(([key,name])=>`<a class="button ${tab===key?'dark':'secondary'}" href="/admin?tab=${key}" ${tab===key?'aria-current="page"':''}>${name}</a>`).join('')}</nav>`;
  let content,mount=()=>{};
  if(tab==='orders'){
    const orders=await api('admin/orders');
    content=orders.length?`<div class="fields">${orders.map(o=>`<article class="panel fields"><h2>${x(o.number)} · ${money(o.total)}</h2>
      <p>${x(o.customer.name)} · ${x(o.customer.phone)} · ${x(o.customer.city)}, ${x(o.customer.country)}</p><p>${x(o.customer.address)}</p>
      <ul class="specs">${o.items.map(item=>`<li><span>${item.quantity} × ${x(item.title)} · ${x(item.label)}</span><strong>${money(item.price*item.quantity)}</strong></li>`).join('')}</ul>
      <p class="muted">${x(o.created.slice(0,10))} · Shipping ${money(o.shipping)} · Cash on delivery</p>
      <form class="fields status-form"><input type="hidden" name="number" value="${x(o.number)}">${select('status','Status',statusNames.map(status=>[status,status]),o.status)}<div>${submit('Update status')}</div></form>
      </article>`).join('')}</div>`:'<div class="empty"><h2>No orders yet</h2></div>';
    mount=()=>main.querySelectorAll('.status-form').forEach(form=>bind(form,async f=>{
      await api('admin/order-status',serialize(f));message(f,'Status updated.');
    }));
  } else if(tab==='categories'){
    const category=config.categories.find(c=>c.slug===url.searchParams.get('edit'))||{};
    content=`<div class="panel fields"><div class="admin-nav">${config.categories.map(c=>`<a class="button secondary" href="/admin?tab=categories&edit=${encodeURIComponent(c.slug)}">${x(c.name)}</a>`).join('')}</div>
      <form class="fields" id="category-editor"><h2>${category.slug?'Edit category':'Add category'}</h2>
      ${label('name','Category name',category.name,'text','required')}
      ${label('slug','Category ID',category.slug,'text',category.slug?'readonly':'')}
      ${label('image','Category image URL',category.image)}
      ${label('rank','Display position',category.rank??20,'number','min="0" required')}
      <div>${submit('Save category')}</div></form></div>`;
    mount=()=>bind(main.querySelector('#category-editor'),async f=>{
      const saved=await api('admin/categories',serialize(f));location.assign('/admin?tab=categories&edit='+encodeURIComponent(saved.slug));
    });
  } else if(tab==='shipping'){
    const zones=await api('admin/shipping');
    content=`<form class="panel fields" id="zones-editor">
      <h2>Shipping zones & payment options</h2><p class="muted">Each destination uses a country code, shipping fee in EUR cents, additional business days and a cash-on-delivery setting. Card payments require a linked payment provider.</p>
      ${area('zones','Country configuration JSON',JSON.stringify(zones,null,2),'rows="11" required')}
      <div>${submit('Save shipping settings')}</div></form>`;
    mount=()=>bind(main.querySelector('#zones-editor'),async f=>{
      await api('admin/shipping',{zones:JSON.parse(f.elements.zones.value)});message(f,'Settings saved.');
    });
  } else if(tab==='import'){
    content=`<form class="panel fields" id="csv-editor">
      <h2>Import catalog CSV</h2><p class="muted">Validate first. Products are imported as drafts. Use department IDs such as electronics or beauty. Multiple rows with the same slug create variants.</p>
      <a class="button secondary" download="ironshark-catalog-template.csv" href="data:text/csv;charset=utf-8,${encodeURIComponent(csvExample)}">Download CSV template</a>
      <label class="field">CSV file <input type="file" accept=".csv,text/csv" id="csv-file"></label>
      ${area('csv','CSV content','','rows="10" required')}
      <div><button class="button secondary" type="submit" data-intent="validate">Validate CSV</button> <button class="button" type="submit" data-intent="import">Import drafts</button> <span role="status" data-admin-message class="muted"></span></div><ul id="csv-errors" class="specs"></ul></form>`;
    mount=()=>{
      const form=main.querySelector('#csv-editor');
      form.querySelector('#csv-file').addEventListener('change',async event=>{
        const file=event.target.files[0];
        if(!file)return;
        if(file.size>250000) return message(form,'File exceeds 250 KB.',true);
        form.elements.csv.value=await file.text();
      });
      bind(form,async (f,btn)=>{
        const ul=f.querySelector('#csv-errors');
        ul.replaceChildren();
        const result=await api('admin/import',{csv:f.elements.csv.value,commit:btn.dataset.intent==='import'});
        ul.innerHTML=result.errors.map(error=>`<li>Row ${error.line}: ${x(error.message)}</li>`).join('');
        if(result.errors.length) message(f,'Correct the flagged rows and try again.',true);
        else message(f,result.imported?`${result.imported} draft products imported.`:`${result.rows} rows passed validation.`);
      });
    };
  } else {
    const edit=url.searchParams.get('edit');
    const page=Math.max(1,Number(url.searchParams.get('page'))||1);
    const [products,product]=await Promise.all([api('admin/products?page='+page),edit&&edit!=='new'?api('admin/product/'+encodeURIComponent(edit)):Promise.resolve(null)]);
    const p=product||{};
    const defaultVariants=[{sku:'',label:'Standard',price:0,stock:0,days_min:7,days_max:20,attrs:{}}];
    const editor=edit?`<form class="panel fields admin-editor" id="product-editor"><h2>${p.slug?'Edit product':'Add product'}</h2>
      <div class="fields two">${label('title','Product title',p.title,'text','required')}
      ${label('slug','Product URL ID',p.slug,'text',p.slug?'readonly':'')}
      ${select('category','Category',config.categories.map(c=>[c.slug,c.name]),p.category)}
      ${label('subcategory','Subcategory',p.subcategory,'text','required')}
      <div class="full">${area('description','Description',p.description)}</div>
      ${label('keywords','Search keywords',p.keywords)}
      <label class="option"><input type="checkbox" name="published" ${p.published?'checked':''}> Approve & publish</label>
      ${area('images','Product image URLs, one per line',(p.images||[]).join('\n'))}
      ${area('specs','Specifications JSON',JSON.stringify(p.specs||{},null,2))}
      <div class="full">${area('variants','Variants JSON. Amounts are in EUR cents. Add compareVerified: true only for a verified previous price.',JSON.stringify(p.variants||defaultVariants,null,2),'rows="12" required')}</div>
      </div><h2>Private supplier details</h2><div class="fields two">${label('supplier','Supplier',p.supplier?.name)}
      ${label('supplier_url','Source URL',p.supplier?.url,'url')}${label('supplier_sku','Supplier SKU',p.supplier?.sku)}
      ${label('supplier_cost','Supplier cost (EUR cents)',p.supplier?.cost,'number','min="0"')}
      ${label('lead_time','Supplier lead time',p.supplier?.leadTime)}</div><div>${submit('Save product')}</div></form>`:'';
    content=`<div class="panel fields"><div class="section-head"><h2>Products</h2><a class="button secondary" href="/admin?edit=new#product-editor">Add product</a></div>
      <div class="admin-table"><table><thead><tr><th>Product</th><th>Category</th><th>Status</th><th>Edit</th></tr></thead><tbody>
      ${products.map(item=>`<tr><td>${x(item.title)}</td><td>${x(config.categories.find(c=>c.slug===item.category)?.name||item.category)}</td><td>${item.published?'Published':'Draft'}</td><td><a class="button secondary" href="/admin?edit=${encodeURIComponent(item.slug)}#product-editor">Edit</a></td></tr>`).join('')}
      </tbody></table></div><div class="admin-nav">${page>1?`<a class="button secondary" href="/admin?page=${page-1}">Previous</a>`:''}${products.length===200?`<a class="button secondary" href="/admin?page=${page+1}">Next</a>`:''}</div></div>${editor}`;
    mount=()=>bind(main.querySelector('#product-editor'),async f=>{
      const data=serialize(f);
      const record={...data,published:data.published==='on',specs:JSON.parse(data.specs||'{}'),
        images:data.images.split(/\r?\n/).map(value=>value.trim()).filter(Boolean),variants:JSON.parse(data.variants),
        supplier:{name:data.supplier,url:data.supplier_url,sku:data.supplier_sku,cost:data.supplier_cost,leadTime:data.lead_time}};
      const saved=await api('admin/product',record);location.assign('/admin?edit='+encodeURIComponent(saved.slug)+'#product-editor');
    });
  }
  return {markup:block('Store administration',nav+content),mount:()=>{
    mount();
    if(location.hash) document.getElementById(location.hash.slice(1))?.scrollIntoView();
  }};
}
