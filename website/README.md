# Blini Group catalog

This Albanian-language storefront demo uses HTML, CSS and vanilla JavaScript. It works offline. Open [index.html](index.html) in a modern browser. For a shared cart between the catalog and product pages, serve this directory from a local static server, e.g. with Python 3.

```sh
python -m http.server 8080 --bind 127.0.0.1
```

Visit http://127.0.0.1:8080/ and try the following.

1. Filter the 14 products across nine categories, or search for `SPC`.
2. Open a product from its card or from the gallery. Add it to the cart.
3. Return to the catalog, open **Shporta**, change the quantity and use **Shkarko listën** to download a text file.

The product data and cart helpers live in [catalog.js](catalog.js). The demo stores only product IDs and quantities in browser storage. Product icons illustrate the categories. The sample contact address is inactive. There are no live orders, transactions, messaging services or account controls.
