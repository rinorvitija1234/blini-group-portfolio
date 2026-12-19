let activeFilter = "all";
let query = "";


const $ = (selector) => document.querySelector(selector);
const $$ = (selector) => [...document.querySelectorAll(selector)];
const icons = {
  search: '<svg viewBox="0 0 24 24"><circle cx="11" cy="11" r="7"/><path d="m20 20-4-4"/></svg>',
  bag: '<svg viewBox="0 0 24 24"><path d="M5 8h14l-1 12H6L5 8Z"/><path d="M9 9V6a3 3 0 0 1 6 0v3"/></svg>'
};

$$("[data-icon]").forEach((el) => { el.innerHTML = icons[el.dataset.icon] || ""; });

function productVisual(product) {
  const image = primaryImage(product);
  return image && mediaTypeFor(product, image) !== "video" ? `style="background-image:url('${image}')"` : `data-placeholder="${product.name}"`;
}
function mediaClass(product, baseClass) { return `${baseClass} ${primaryImage(product) ? "has-media" : "placeholder-image"}`; }
function mediaContent(product) {
  const image = primaryImage(product);
  if (image && mediaTypeFor(product, image) === "video") {
    return `<video class="product-video" src="${image}" muted playsinline loop controls></video>`;
  }
  return "";
}
function specsList(product) { return product.specs.map((spec) => `<li>${spec}</li>`).join(""); }

function renderGallery() {
  const gallery = $("#gallery-grid");
  const empty = $("#gallery-empty");
  if (!gallery || !empty) return;
  const items = products.flatMap((product) => productImages(product)
    .map((image) => ({ product, image, type: mediaTypeFor(product, image) }))).slice(0, 12);
  gallery.innerHTML = items.map((item, index) => `
    <figure class="gallery-card ${index % 5 < 2 ? "wide" : ""}">
      <a href="product.html?id=${item.product.id}">
      ${item.type === "video" ? `<video src="${item.image}" controls playsinline muted></video>` : `<img src="${item.image}" alt="${item.product.name}" loading="lazy">`}
      <figcaption>${item.product.name}</figcaption></a>
    </figure>
  `).join("");
  empty.hidden = Boolean(items.length);
}

function updateCategoryMedia() {
  $$(".category-card").forEach((card) => {
    const product = products.find((entry) => entry.category === card.dataset.filter && primaryImage(entry) && mediaTypeFor(entry, primaryImage(entry)) !== "video");
    if (!product) {
      card.classList.remove("has-category-media");
      card.style.removeProperty("background-image");
      return;
    }
    card.classList.add("has-category-media");
    card.style.setProperty("background-image", `url('${primaryImage(product)}')`, "important");
  });
}

function renderProducts() {
  const list = products.filter((product) => {
    const text = `${product.name} ${product.desc} ${product.specs.join(" ")}`.toLowerCase();
    return (activeFilter === "all" || product.category === activeFilter) && text.includes(query);
  });

  $("#product-grid").innerHTML = list.map((product) => `
    <article class="product-card" data-id="${product.id}">
      <div class="${mediaClass(product, "product-image")}" ${productVisual(product)}>
        ${mediaContent(product)}
        <span class="product-badge">${product.label}</span>
        ${primaryImage(product) ? "" : '<span class="photo-note">Pa ilustrim</span>'}
        <button class="quick-view">Shiko detajet</button>
      </div>
      <div class="product-info">
        <div class="product-meta">
          <div>
            <h3>${product.name}</h3>
            <p>${product.category.toUpperCase()}</p>
            <ul class="product-specs">${specsList(product)}</ul>
            <span class="product-price">${money(product.price)}${product.price ? ` / ${product.unit}` : ""}</span>
          </div>
          <button class="add-cart" aria-label="Shto ${product.name} në shportë">+</button>
        </div>
      </div>
    </article>
  `).join("");

  $(".empty-state").hidden = Boolean(list.length);
}

function saveCart() { storeCart(); renderCart(); }

function addToCart(id) {
  const found = cart.find((item) => item.id === id);
  found ? found.qty += 1 : cart.push({ id, qty: 1 });
  saveCart();
  $(".toast").classList.add("show");
  setTimeout(() => $(".toast").classList.remove("show"), 2200);
}

function renderCart() {
  const count = cart.reduce((sum, item) => sum + item.qty, 0);
  $("#cart-count").textContent = count;
  $("#cart-item-total").textContent = count;

  $("#cart-items").innerHTML = cart.map((item) => {
    const product = products.find((entry) => entry.id === item.id);
    return `
      <div class="cart-row">
        <div class="${mediaClass(product, "cart-thumb")}" ${productVisual(product)}>${mediaContent(product)}</div>
        <div>
          <h4>${product.name}</h4>
          <p>${money(product.price)}${product.price ? ` / ${product.unit}` : ""}</p>
          <div class="qty">
            <button data-action="minus" data-id="${product.id}">−</button>
            <b>${item.qty}</b>
            <button data-action="plus" data-id="${product.id}">+</button>
          </div>
        </div>
        <button class="remove-item" data-action="remove" data-id="${product.id}">×</button>
      </div>
    `;
  }).join("");

  const total = cart.reduce((sum, item) => sum + products.find((entry) => entry.id === item.id).price * item.qty, 0);
  $("#cart-total").textContent = money(total);
  $(".cart-empty").classList.toggle("hide", count > 0);
  $(".cart-footer").classList.toggle("hide", count === 0);
}

function toggleCart(open = true) {
  $(".cart-drawer").classList.toggle("open", open);
  $(".overlay").classList.toggle("open", open);
  $(".cart-drawer").setAttribute("aria-hidden", !open);
  document.body.style.overflow = open ? "hidden" : "";
}

function openProduct(id) {
  window.location.href = `product.html?id=${encodeURIComponent(id)}`;
}

renderProducts();
renderCart();
renderGallery();
updateCategoryMedia();

window.addEventListener("pageshow", () => {
  cart = readCart();
  renderCart();
});

$("#product-grid").addEventListener("click", (event) => {
  const card = event.target.closest(".product-card");
  if (!card) return;
  const id = Number(card.dataset.id);
  if (event.target.closest(".add-cart")) addToCart(id);
  if (event.target.closest(".quick-view")) openProduct(id);
});

$$(".filter").forEach((button) => button.addEventListener("click", () => {
  activeFilter = button.dataset.filter;
  $$(".filter").forEach((entry) => entry.classList.toggle("active", entry === button));
  renderProducts();
}));

$$(".category-card").forEach((button) => button.addEventListener("click", () => {
  activeFilter = button.dataset.filter;
  $$(".filter").forEach((entry) => entry.classList.toggle("active", entry.dataset.filter === activeFilter));
  renderProducts();
  $("#produktet").scrollIntoView();
}));

$$("[data-offer-filter]").forEach((button) => button.addEventListener("click", () => {
  activeFilter = button.dataset.offerFilter;
  $$(".filter").forEach((entry) => entry.classList.toggle("active", entry.dataset.filter === activeFilter));
  renderProducts();
}));

$(".search-toggle").addEventListener("click", () => {
  $(".search-panel").classList.toggle("open");
  setTimeout(() => $("#global-search").focus(), 200);
});

$("#global-search").addEventListener("input", (event) => {
  query = event.target.value.toLowerCase().trim();
  renderProducts();
  if (query) $("#produktet").scrollIntoView({ block: "start" });
});

$(".cart-button").addEventListener("click", () => toggleCart());
$(".drawer-close").addEventListener("click", () => toggleCart(false));
$(".overlay").addEventListener("click", () => toggleCart(false));

$("#cart-items").addEventListener("click", (event) => {
  const button = event.target.closest("[data-action]");
  if (!button) return;
  const item = cart.find((entry) => entry.id === Number(button.dataset.id));
  if (button.dataset.action === "plus") item.qty += 1;
  if (button.dataset.action === "minus") item.qty = Math.max(1, item.qty - 1);
  if (button.dataset.action === "remove") cart = cart.filter((entry) => entry.id !== Number(button.dataset.id));
  saveCart();
});

$(".checkout").addEventListener("click", () => {
  const lines = cart.map((item) => {
    const product = products.find((entry) => entry.id === item.id);
    return `• ${product.name} × ${item.qty}`;
  });
  const text = ["Blini Group - Listë demonstrimi", "", ...lines, "", "Asnjë porosi nuk është dërguar."].join("\n");
  const link = document.createElement("a");
  link.href = URL.createObjectURL(new Blob([text], { type: "text/plain;charset=utf-8" }));
  link.download = "blini-demo.txt";
  link.click();
  setTimeout(() => URL.revokeObjectURL(link.href), 1000);
});

$(".menu-button").addEventListener("click", (event) => {
  const open = $(".site-header").classList.toggle("menu-open");
  event.currentTarget.setAttribute("aria-expanded", open);
});

$$(".desktop-nav a").forEach((link) => link.addEventListener("click", () => {
  $(".site-header").classList.remove("menu-open");
  $(".menu-button").setAttribute("aria-expanded", false);
}));

document.addEventListener("keydown", (event) => {
  if (event.key === "Escape") {
    toggleCart(false);
    $(".site-header").classList.remove("menu-open");
    $(".menu-button").setAttribute("aria-expanded", false);
    $(".search-panel").classList.remove("open");
  }
});
