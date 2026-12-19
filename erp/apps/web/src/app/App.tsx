import { Navigate, Outlet, Route, Routes } from 'react-router-dom';
import { lazy, Suspense } from 'react';
import { useAuth } from '../auth/AuthContext';
import { AppLayout } from '../components/AppLayout';
const LoginPage = lazy(() => import('../pages/LoginPage'));
const DashboardPage = lazy(() => import('../pages/DashboardPage'));
const ProductsPage = lazy(() => import('../pages/ProductsPage'));
const ProductFormPage = lazy(() => import('../pages/ProductFormPage'));
const ProductDetailsPage = lazy(() => import('../pages/ProductDetailsPage'));
const InventoryPage = lazy(() => import('../pages/InventoryPage'));
const EntityPage = lazy(() => import('../pages/EntityPage'));
const DocumentsPage = lazy(() => import('../pages/DocumentsPage'));
const ReportsPage = lazy(() => import('../pages/ReportsPage'));
const SettingsPage = lazy(() => import('../pages/SettingsPage'));
const PointOfSalePage = lazy(() => import('../pages/PointOfSalePage'));
const NotFoundPage = lazy(() => import('../pages/NotFoundPage'));

function Protected() {
  const { user, loading } = useAuth();
  if (loading) return <div className="app-loader"><span className="loader-mark">BG</span><span>Po ngarkohet sistemi…</span></div>;
  return user ? <AppLayout><Outlet /></AppLayout> : <Navigate to="/login" replace />;
}

export default function App() {
  return <Suspense fallback={<div className="app-loader"><span className="loader-mark">BG</span><span>Po ngarkohet…</span></div>}><Routes>
    <Route path="/login" element={<LoginPage />} />
    <Route element={<Protected />}>
      <Route index element={<Navigate to="/dashboard" replace />} />
      <Route path="/dashboard" element={<DashboardPage />} />
      <Route path="/products" element={<ProductsPage />} />
      <Route path="/products/new" element={<ProductFormPage />} />
      <Route path="/products/:id/edit" element={<ProductFormPage />} />
      <Route path="/products/:id" element={<ProductDetailsPage />} />
      <Route path="/categories" element={<EntityPage type="categories" />} />
      <Route path="/warehouses" element={<EntityPage type="warehouses" />} />
      <Route path="/stock" element={<InventoryPage view="stock" />} />
      <Route path="/stock/movements" element={<InventoryPage view="movements" />} />
      <Route path="/stock/transfer" element={<InventoryPage view="transfer" />} />
      <Route path="/suppliers" element={<EntityPage type="suppliers" />} />
      <Route path="/customers" element={<EntityPage type="customers" />} />
      <Route path="/purchases" element={<DocumentsPage type="purchases" />} />
      <Route path="/purchase-orders" element={<DocumentsPage type="purchase-orders" />} />
      <Route path="/sales" element={<DocumentsPage type="sales" />} />
      <Route path="/sales/pos" element={<PointOfSalePage />} />
      <Route path="/quotations" element={<DocumentsPage type="quotations" />} />
      <Route path="/sales-orders" element={<DocumentsPage type="sales-orders" />} />
      <Route path="/invoices" element={<DocumentsPage type="invoices" />} />
      <Route path="/payments" element={<EntityPage type="payments" />} />
      <Route path="/expenses" element={<EntityPage type="expenses" />} />
      <Route path="/reports" element={<ReportsPage />} />
      <Route path="/users" element={<EntityPage type="users" />} />
      <Route path="/roles" element={<EntityPage type="roles" />} />
      <Route path="/audit-logs" element={<EntityPage type="audit" />} />
      <Route path="/notifications" element={<EntityPage type="notifications" />} />
      <Route path="/settings" element={<SettingsPage />} />
      <Route path="/company" element={<SettingsPage companyOnly />} />
    </Route>
    <Route path="*" element={<NotFoundPage />} />
  </Routes></Suspense>;
}
