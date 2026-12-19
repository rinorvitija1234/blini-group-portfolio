// Static sample data shared by both pages.
const products = [
  {
    "id": 1,
    "name": "Pllaka SPC Hidroizoluese",
    "category": "pllaka",
    "label": "Hidroizoluese",
    "price": 0,
    "unit": "Kërko ofertë",
    "image": "assets/item-1.svg",
    "mediaType": "image",
    "images": [],
    "desc": "Dysheme moderne SPC për shtëpi, lokale dhe ambiente me lagështi.",
    "specs": [
      "Rezistente ndaj ujit",
      "Montim click",
      "Mirëmbajtje e lehtë",
      "Pamje druri/guri"
    ]
  },
  {
    "id": 11,
    "name": "Vinyl",
    "category": "vinyl",
    "label": "Dysheme",
    "price": 0,
    "unit": "Kërko ofertë",
    "image": "assets/item-11.svg",
    "mediaType": "image",
    "images": [],
    "desc": "Vinyl për dysheme moderne me pamje druri, praktik për shtëpi dhe lokale.",
    "specs": [
      "Pamje moderne",
      "Mirëmbajtje e lehtë",
      "Zgjedhje teksturash",
      "Për përdorim të përditshëm"
    ]
  },
  {
    "id": 2,
    "name": "HPL për Kuzhina",
    "category": "kuzhina",
    "label": "Me porosi",
    "price": 0,
    "unit": "Kërko ofertë",
    "image": "assets/item-2.svg",
    "mediaType": "image",
    "images": [],
    "desc": "Material HPL për kuzhina moderne, fronte, banakë dhe kombinime me porosi.",
    "specs": [
      "Rezistencë e lartë",
      "Ngjyra dhe tekstura të ndryshme",
      "Kundër gërvishtjeve",
      "Për projekte familjare e biznesi"
    ]
  },
  {
    "id": 3,
    "name": "HPL për Fasada Ventiluese",
    "category": "fasada",
    "label": "Premium",
    "price": 0,
    "unit": "Kërko ofertë",
    "image": "assets/item-3.svg",
    "mediaType": "image",
    "images": [],
    "desc": "Pllaka HPL për fasada ventiluese me pamje moderne dhe qëndrueshmëri të lartë.",
    "specs": [
      "Për përdorim të jashtëm",
      "Rezistente ndaj motit",
      "Pamje arkitekturore",
      "Mirëmbajtje minimale"
    ]
  },
  {
    "id": 4,
    "name": "Pllaka për Kuzhina",
    "category": "pllaka",
    "label": "Praktike",
    "price": 0,
    "unit": "Kërko ofertë",
    "image": "assets/item-4.svg",
    "mediaType": "image",
    "images": [],
    "desc": "Pllaka për dysheme dhe mur kuzhine, të lehta për pastrim dhe kombinim.",
    "specs": [
      "Sipërfaqe rezistente",
      "Për mur dhe dysheme",
      "Dizajne moderne",
      "Përshtaten me mobilim"
    ]
  },
  {
    "id": 5,
    "name": "WC Inteligjente",
    "category": "sanitari",
    "label": "Smart",
    "price": 0,
    "unit": "Kërko ofertë",
    "image": "assets/item-5.svg",
    "mediaType": "image",
    "images": [],
    "desc": "WC inteligjente për banjo moderne me funksione komode dhe higjienike.",
    "specs": [
      "Funksione automatike",
      "Dizajn modern",
      "Komoditet i lartë",
      "Për banjo premium"
    ]
  },
  {
    "id": 6,
    "name": "Pllaka me Format XXL",
    "category": "pllaka",
    "label": "XXL",
    "price": 0,
    "unit": "Kërko ofertë",
    "image": "assets/item-6.svg",
    "mediaType": "image",
    "images": [],
    "desc": "Pllaka të mëdha për pamje luksoze, me më pak fuga dhe efekt më të pastër.",
    "specs": [
      "Format i madh",
      "Pamje elegante",
      "Më pak fuga",
      "Për ambiente moderne"
    ]
  },
  {
    "id": 7,
    "name": "Panele Dekorative",
    "category": "fasada",
    "label": "Dekor",
    "price": 0,
    "unit": "Kërko ofertë",
    "image": "assets/item-7.svg",
    "mediaType": "image",
    "images": [],
    "desc": "Panele dekorative për mure, ambiente të brendshme dhe detaje moderne.",
    "specs": [
      "Dekorim muri",
      "Shumë stile",
      "Aplikim i shpejtë",
      "Efekt modern"
    ]
  },
  {
    "id": 8,
    "name": "Lavaman Inteligjent",
    "category": "sanitari",
    "label": "Dizajn",
    "price": 0,
    "unit": "Kërko ofertë",
    "image": "assets/item-8.svg",
    "mediaType": "image",
    "images": [],
    "desc": "Lavamanë modernë me funksione praktike dhe dizajn të pastër.",
    "specs": [
      "Material cilësor",
      "Pamje minimaliste",
      "Lehtë për pastrim",
      "Përshtatet me banjo moderne"
    ]
  },
  {
    "id": 12,
    "name": "Lavamanë për Banjo",
    "category": "lavamane",
    "label": "Banjo",
    "price": 0,
    "unit": "Kërko ofertë",
    "image": "assets/item-12.svg",
    "mediaType": "image",
    "images": [],
    "desc": "Lavamanë për banjo në stile moderne, praktikë për shtëpi, lokale dhe projekte të reja.",
    "specs": [
      "Modele të ndryshme",
      "Material cilësor",
      "Përshtaten me mobilje banjo",
      "Pamje moderne"
    ]
  },
  {
    "id": 13,
    "name": "Aspiratorë",
    "category": "aspiratora",
    "label": "Kuzhinë",
    "price": 0,
    "unit": "Kërko ofertë",
    "image": "assets/item-13.svg",
    "mediaType": "image",
    "images": [],
    "desc": "Aspiratorë për kuzhina moderne, me dizajne praktike për ajrosje dhe pamje të pastër.",
    "specs": [
      "Për kuzhina moderne",
      "Modele të ndryshme",
      "Funksion praktik",
      "Përshtatje me projekt"
    ]
  },
  {
    "id": 14,
    "name": "Kompakt",
    "category": "kompakt",
    "label": "Kompakt",
    "price": 0,
    "unit": "Kërko ofertë",
    "image": "assets/item-14.svg",
    "mediaType": "image",
    "images": [],
    "desc": "Kompakt për projekte moderne, banjo, kuzhina dhe ambiente ku kërkohet material praktik e rezistent.",
    "specs": [
      "Material rezistent",
      "Pamje moderne",
      "Për projekte me porosi",
      "Lehtë për mirëmbajtje"
    ]
  },
  {
    "id": 9,
    "name": "Aksesorë për Kuzhina",
    "category": "kuzhina",
    "label": "Aksesorë",
    "price": 0,
    "unit": "Kërko ofertë",
    "image": "assets/item-9.svg",
    "mediaType": "image",
    "images": [],
    "desc": "Aksesorë funksionalë për kuzhina: mekanizma, organizues dhe detaje praktike.",
    "specs": [
      "Organizim praktik",
      "Mekanizma cilësorë",
      "Për kuzhina me porosi",
      "Zgjidhje moderne"
    ]
  },
  {
    "id": 10,
    "name": "Shtrafa dhe Materiale Ndihmëse",
    "category": "materiale",
    "label": "Montim",
    "price": 0,
    "unit": "Kërko ofertë",
    "image": "assets/item-10.svg",
    "mediaType": "image",
    "images": [],
    "desc": "Materiale ndihmëse për montim dhe përfundim profesional të projektit.",
    "specs": [
      "Shtrafa",
      "Ngjitës dhe profile",
      "Pajisje ndihmëse",
      "Për instalim korrekt"
    ]
  }
];

const cartKey = "blini-portfolio-cart";
function readCart() {
  try {
    const data = JSON.parse(localStorage.getItem(cartKey));
    return Array.isArray(data) ? data.filter(item =>
      item && products.some(p => p.id === item.id) &&
      Number.isSafeInteger(item.qty) && item.qty > 0) : [];
  } catch { return []; }
}
let cart = readCart();

function storeCart() {
  try { localStorage.setItem(cartKey, JSON.stringify(cart)); }
  catch { /* Keep the current page usable if storage is blocked. */ }
}

function productImages(product) {
  const images = Array.isArray(product.images) ? product.images.filter(Boolean) : [];
  if (product.image && !images.includes(product.image)) images.unshift(product.image);
  return images;
}
function primaryImage(product) { return productImages(product)[0] || ""; }
function mediaTypeFor(product, src) {
  if (product.mediaTypes && product.mediaTypes[src]) return product.mediaTypes[src];
  return /\.(mp4|webm|mov|m4v)$/i.test(src) ? "video" : product.mediaType || "image";
}
function money(price) { return price ? `€${price.toFixed(2)}` : "Kërko ofertë"; }
