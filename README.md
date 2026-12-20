# Rinor Vitija · Software portfolio

I build web interfaces and data tools with React, TypeScript, JavaScript, C# and SQL. The projects below include coursework and AI-assisted prototypes. All examples are for local evaluation with fictional data.

## Start here

| Project | Review path |
| --- | --- |
| [Inventory interface](erp/) | Follow an inventory transfer from a React screen to a PostgreSQL transaction. |
| [Storefront and checkout](projects/marketplace/) | Run four automated tests for search, product variants, checkout and imports. |
| [Interactive 3D viewer](projects/product-viewer/) | Rotate the model and inspect the opening mechanism with a keyboard or pointer. |
| [Flight reservations](projects/flight-reservations/) | Compare the three SQL views with the results shown in the browser. |

[Browse all 22 additional projects and their setup instructions](projects/) · [Frontend review task](projects/REVIEW.md)

## Blini Group

Two software projects from my student portfolio. The website helps a visitor find a product. The inventory application tracks what happens to stock when a sale is made or goods move between warehouses.

| Project | What to try | Technology |
| --- | --- | --- |
| [Catalog website](website/) | Find a product, open its details and download a shopping list. | HTML, CSS, JavaScript |
| [Inventory and sales application](erp/) | Review warehouse balances, stock movements, orders and point of sale. | C#, ASP.NET Core, Entity Framework Core, PostgreSQL, React, TypeScript |

## A closer look at the code

**How do you move stock without losing items?** In the [inventory service](erp/apps/api/Services/InventoryService.cs), a transfer creates two movements linked by the same reference. The source and destination updates share one database transaction. If either update fails, neither change is committed.

**What counts as available stock?** Ten units on hand with three already reserved leaves seven available. The [business rule tests](erp/tests/BliniGroup.Api.Tests/BusinessRulesTests.cs) cover an attempt to take eight. They also check the order of discount and tax calculations on an invoice.

**How does the catalog work?** Start in the [website](website/README.md) for the local preview instructions. It runs separately from the ERP so a reviewer can try the catalog without setting up a database.

## About these copies

These are portfolio demos prepared with AI assistance. They use sample data and exclude private deployments, live customer information and original account credentials. They are intended for local review. Each directory contains setup instructions.

Rinor Vitija
