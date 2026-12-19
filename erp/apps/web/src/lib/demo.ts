// Synthetic form defaults for the portfolio build. The API supplies dashboard records.
export const demoProducts = [
  { id: 'demo-product', name: 'Produkt demo', sku: 'DEMO-1', barcode: 'DEMO-1', category: 'Demo', brand: 'Demo', unit: 'copë', purchasePrice: 1, customsDutyAmount: 0, importVatAmount: 0, sellingPrice: 2, currentStock: 1, reservedStock: 0, availableStock: 1, minStock: 1, status: 'Active' },
];
export const demoInvoices = [];
export const demoCustomers = [{ id: 'demo-customer', name: 'Klient demo' }];
export const demoSuppliers = [{ id: 'demo-supplier', name: 'Furnitor demo' }];
export const demoDashboard = {
  totalProducts: 0, stockValue: 0, salesToday: 0, salesMonth: 0, unpaid: 0,
  lowStock: [], recentSales: [], movements: [], warehouses: [], salesChart: [], topCustomers: [],
};
