# Frontend review exercise · A shopping list that survives navigation

This is a reproducible exercise based on the [Blini Group catalog](../website/). The goal is to verify what a visitor can do, including the contents of the exported file.

## Setup

Serve the website directory on localhost following its [setup instructions](../website/README.md). Start with an empty cart in a fresh browser profile. Keep the same host and port throughout the exercise.

## Test procedure

1. Search for `SPC`. Open one matching item and write down its name.
2. Add it once, return to the catalog and open **Shporta**.
3. Set the quantity to three. Close the cart, navigate to the product and return to the catalog.
4. Reopen the cart, choose **Shkarko listën** and open the downloaded text file.
5. Remove the item. Reload the catalog and check the cart again.

## Acceptance criteria

| Check | Expected result |
| --- | --- |
| Identity | The name in the cart matches the selected product. |
| Quantity | There is one line for the product with quantity three after navigation. |
| Export | The text file contains the same item and quantity as the cart. |
| Removal | The cart is still empty after a reload. |

If the file is missing because the browser blocked the download, record the result as blocked and repeat with downloads enabled. For a failure, report the browser, viewport size, last successful step, expected result and actual result.

## A second exercise for API review

Run `node --test tests/checkout.test.mjs` in [marketplace](marketplace/). Read the test that changes the submitted total and requests unavailable stock. Verify that the valid order succeeds and the invalid attempts do not create extra orders. The [reference implementation](marketplace/worker.mjs) calculates the quote on the server.
