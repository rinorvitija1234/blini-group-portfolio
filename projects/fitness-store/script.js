const mobileToggle = document.querySelector('.mobile-menu-toggle');
const mobileMenu = document.querySelector('.mobile-menu');
const cartDrawer = document.querySelector('.cart-drawer');
const cartToggle = document.querySelector('.cart-toggle');
const drawerClose = document.querySelector('.drawer-close');
const addCartButtons = document.querySelectorAll('.add-cart');
const cartItemsContainer = document.querySelector('.cart-items');
const checkoutBtn = document.querySelector('.checkout-btn');
const continueShopping = document.querySelector('.continue-shopping');
const cartCount = document.querySelector('.cart-count');
const cartTotalValue = document.querySelector('.cart-total strong');
const toast = document.querySelector('.toast');
const faqToggles = document.querySelectorAll('.faq-toggle');
const productQuantityControls = document.querySelectorAll('.product-page .selectors .qty-btn');
const revealElements = document.querySelectorAll('.reveal');

let cart = [];

const toggleMobileMenu = () => {
  mobileMenu.classList.toggle('open');
};

const openCart = () => {
  cartDrawer.classList.add('open');
};

const closeCart = () => {
  cartDrawer.classList.remove('open');
};

const updateCartCount = () => {
  const quantity = cart.reduce((total, item) => total + item.quantity, 0);
  cartCount.textContent = quantity;
};

const updateCartDisplay = () => {
  cartItemsContainer.innerHTML = '';
  let total = 0;
  cart.forEach((item, index) => {
    total += item.price * item.quantity;
    const row = document.createElement('div');
    row.className = 'cart-item';
    row.innerHTML = `
      <div class="cart-item-info">
        <strong>${item.name}</strong>
        <span>€${item.price.toFixed(2)}</span>
      </div>
      <div class="cart-item-actions">
        <button data-index="${index}" class="qty-btn" data-action="decrease">-</button>
        <span>${item.quantity}</span>
        <button data-index="${index}" class="qty-btn" data-action="increase">+</button>
        <button data-index="${index}" class="remove-btn">Remove</button>
      </div>
    `;
    cartItemsContainer.appendChild(row);
  });
  cartTotalValue.textContent = `€${total.toFixed(2)}`;
  updateCartCount();
};

const showToast = (message) => {
  toast.textContent = message;
  toast.classList.add('visible');
  setTimeout(() => toast.classList.remove('visible'), 2400);
};

const addItemToCart = (name, price, quantity = 1) => {
  const existingItem = cart.find((item) => item.name === name);
  if (existingItem) {
    existingItem.quantity += quantity;
  } else {
    cart.push({ name, price, quantity });
  }
  updateCartDisplay();
  openCart();
  showToast(`${name} added to cart`);
};

const adjustQuantity = (index, action) => {
  const item = cart[index];
  if (!item) return;
  if (action === 'increase') item.quantity += 1;
  if (action === 'decrease' && item.quantity > 1) item.quantity -= 1;
  updateCartDisplay();
};

const removeItem = (index) => {
  cart.splice(index, 1);
  updateCartDisplay();
};

mobileToggle?.addEventListener('click', toggleMobileMenu);
cartToggle?.addEventListener('click', openCart);
drawerClose?.addEventListener('click', closeCart);
continueShopping?.addEventListener('click', closeCart);

addCartButtons.forEach((button) => {
  button.addEventListener('click', () => {
    const quantity = button.closest('.product-page')
      ? Number(button.closest('.product-page').querySelector('.qty-input')?.value) || 1
      : 1;
    addItemToCart(button.dataset.name, parseFloat(button.dataset.price), quantity);
  });
});

productQuantityControls.forEach((button) => {
  button.addEventListener('click', () => {
    const quantityInput = button.closest('.selectors')?.querySelector('.qty-input');
    if (!quantityInput) return;
    let currentValue = Number(quantityInput.value) || 1;
    if (button.dataset.action === 'increase') currentValue += 1;
    if (button.dataset.action === 'decrease' && currentValue > 1) currentValue -= 1;
    quantityInput.value = currentValue;
  });
});

cartItemsContainer.addEventListener('click', (event) => {
  const target = event.target;
  const action = target.dataset.action;
  const index = Number(target.dataset.index);
  if (action === 'increase' || action === 'decrease') {
    adjustQuantity(index, action);
  }
  if (target.classList.contains('remove-btn')) {
    removeItem(index);
  }
});

faqToggles.forEach((toggle) => {
  toggle.addEventListener('click', () => {
    const card = toggle.closest('.faq-card');
    const content = card.querySelector('p');
    const open = card.classList.toggle('open');
    content.style.display = open ? 'block' : 'none';
    toggle.querySelector('span').textContent = open ? '−' : '+';
  });
});

const revealOnScroll = () => {
  const trigger = window.innerHeight * 0.85;
  revealElements.forEach((element) => {
    const top = element.getBoundingClientRect().top;
    if (top < trigger) element.classList.add('visible');
  });
};

window.addEventListener('scroll', revealOnScroll);
window.addEventListener('load', revealOnScroll);

const shopifyHeader = document.querySelector('.site-header');
window.addEventListener('scroll', () => {
  if (window.scrollY > 30) {
    shopifyHeader.style.background = 'rgba(8, 8, 8, 0.95)';
    shopifyHeader.style.borderBottom = '1px solid rgba(255,255,255,0.08)';
  } else {
    shopifyHeader.style.background = 'rgba(8, 8, 8, 0.45)';
    shopifyHeader.style.borderBottom = '1px solid rgba(255,255,255,0.05)';
  }
});

const accordionItems = document.querySelectorAll('.faq-card');
accordionItems.forEach((item) => {
  const toggle = item.querySelector('.faq-toggle');
  toggle.addEventListener('click', () => {
    const openCard = document.querySelector('.faq-card.open');
    if (openCard && openCard !== item) {
      openCard.classList.remove('open');
      openCard.querySelector('p').style.display = 'none';
      openCard.querySelector('span').textContent = '+';
    }
  });
});
