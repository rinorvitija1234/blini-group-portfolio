let currentProduct;
let selectedImage = "";

const $ = (selector) => document.querySelector(selector);
const $$ = (selector) => [...document.querySelectorAll(selector)];

function specsList(product) {
  return (product.specs || []).map((spec) => `<li>${spec}</li>`).join("");
}

function addToCart(id) {
  const found = cart.find((item) => item.id === id);
  found ? found.qty += 1 : cart.push({ id, qty: 1 });
  storeCart();
  $(".toast").classList.add("show");
  setTimeout(() => $(".toast").classList.remove("show"), 2200);
}

function mediaMarkup(src, product, className = "detail-main-media") {
  if (!src) {
    return `<div class="${className} placeholder-image" data-placeholder="${product.name}"><span class="photo-note">Pa ilustrim</span></div>`;
  }
  if (mediaTypeFor(product, src) === "video") {
    return `<video class="${className}" src="${src}" controls playsinline></video>`;
  }
  return `<img class="${className}" src="${src}" alt="${product.name}">`;
}

function renderProduct() {
  const detail = $("#product-detail");
  const images = productImages(currentProduct);
  selectedImage = selectedImage || images[0] || "";
  document.title = `${currentProduct.name} | Blini Group`;

  detail.innerHTML = `
    <section class="detail-shell">
      <div class="detail-gallery">
        <div class="detail-main" id="detail-main">${mediaMarkup(selectedImage, currentProduct)}</div>
        <div class="detail-thumbs" aria-label="Fotot e produktit">
          ${images.length ? images.map((src, index) => `
            <button class="${src === selectedImage ? "active" : ""} ${mediaTypeFor(currentProduct, src) === "video" ? "is-video" : ""}" type="button" data-src="${src}" aria-label="Shiko materialin ${index + 1}" style="${mediaTypeFor(currentProduct, src) === "video" ? "" : `background-image:url('${src}')`}">${mediaTypeFor(currentProduct, src) === "video" ? "▶" : ""}</button>
          `).join("") : ""}
        </div>
      </div>

      <article class="detail-info">
        <span class="eyebrow">${currentProduct.category}</span>
        <h1>${currentProduct.name}</h1>
        <p>${currentProduct.desc || ""}</p>
        <ul class="detail-specs">${specsList(currentProduct)}</ul>
        <div class="detail-price">${currentProduct.price ? `${money(currentProduct.price)} / ${currentProduct.unit}` : currentProduct.unit || "Kërko ofertë"}</div>
        <div class="detail-actions">
          <button class="button primary" id="detail-add">Shto në shportë</button>
          <a class="button glass-dark" href="index.html#produktet">Vazhdo shfletimin</a>
        </div>
      </article>
    </section>
  `;

  $("#detail-add").addEventListener("click", () => addToCart(currentProduct.id));
  $$(".detail-thumbs button").forEach((button) => button.addEventListener("click", () => {
    selectedImage = button.dataset.src;
    $("#detail-main").innerHTML = mediaMarkup(selectedImage, currentProduct);
    $$(".detail-thumbs button").forEach((entry) => entry.classList.toggle("active", entry === button));
  }));
}

function loadProduct() {
  const id = Number(new URLSearchParams(window.location.search).get("id"));
  currentProduct = products.find((product) => product.id === id);

  if (!currentProduct) {
    $("#product-detail").innerHTML = `<section class="detail-loading"><b>Produkti nuk u gjet.</b><a class="button primary" href="index.html#produktet">Kthehu te produktet</a></section>`;
    return;
  }

  renderProduct();
}

loadProduct();
