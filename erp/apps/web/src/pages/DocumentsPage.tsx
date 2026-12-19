import { useEffect, useMemo, useState, type FormEvent } from "react";
import { useQuery } from "@tanstack/react-query";
import {
  Calendar,
  CheckCircle2,
  ChevronDown,
  Download,
  Eye,
  FilePlus2,
  MoreHorizontal,
  Plus,
  Printer,
  Send,
  ShoppingCart,
  X,
} from "lucide-react";
import { toast } from "sonner";
import { api, errorMessage, money, number, shortDate } from "../lib/api";
import {
  demoCustomers as seedCustomers,
  demoInvoices,
  demoProducts as seedProducts,
  demoSuppliers as seedSuppliers,
} from "../lib/demo";
import {
  DataTable,
  type Column,
  Modal,
  PageHeader,
  SearchBox,
  StatusBadge,
} from "../components/ui";
import { useAuth } from "../auth/AuthContext";

type Doc = Record<string, unknown> & { id: string };
type PartyOption = { id: string; name: string };
type ProductOption = {
  id: string;
  name: string;
  purchasePrice: number;
  sellingPrice: number;
};
type WarehouseOption = { id: string; name: string };
const purchaseDemo: Doc[] = [];
const orderDemo: Doc[] = [];
const quoteDemo: Doc[] = [];
const meta: Record<
  string,
  {
    eyebrow: string;
    title: string;
    description: string;
    endpoint: string;
    button: string;
    demo: Doc[];
  }
> = {
  invoices: {
    eyebrow: "SHITJET",
    title: "Faturat",
    description: "Faturat e shitjes, pagesat dhe detyrimet e klientëve.",
    endpoint: "/invoices",
    button: "Faturë e re",
    demo: demoInvoices as unknown as Doc[],
  },
  "sales-orders": {
    eyebrow: "SHITJET",
    title: "Porositë e shitjes",
    description: "Rezervoni stokun dhe ndiqni përmbushjen e porosive.",
    endpoint: "/sales-orders",
    button: "Porosi e re",
    demo: orderDemo,
  },
  quotations: {
    eyebrow: "SHITJET",
    title: "Ofertat",
    description: "Krijoni oferta profesionale dhe konvertojini në porosi.",
    endpoint: "/quotations",
    button: "Ofertë e re",
    demo: quoteDemo,
  },
  purchases: {
    eyebrow: "BLERJET",
    title: "Blerjet",
    description: "Porositë, pranimi i mallrave dhe detyrimet ndaj furnitorëve.",
    endpoint: "/purchases",
    button: "Blerje e re",
    demo: purchaseDemo,
  },
  "purchase-orders": {
    eyebrow: "BLERJET",
    title: "Porositë e blerjes",
    description: "Planifikoni furnizimin dhe pranimin e pjesshëm.",
    endpoint: "/purchases",
    button: "Porosi e re",
    demo: purchaseDemo,
  },
  sales: {
    eyebrow: "SHITJET",
    title: "Qendra e shitjeve",
    description: "Ofertat, porositë dhe faturat në një rrjedhë.",
    endpoint: "/invoices",
    button: "Shitje e re",
    demo: demoInvoices as unknown as Doc[],
  },
};

export default function DocumentsPage({ type }: { type: string }) {
  const { demoMode } = useAuth();
  const cfg = meta[type];
  const isPurchase = type === "purchases" || type === "purchase-orders";
  const isInvoice = type === "invoices" || type === "sales";
  const [search, setSearch] = useState("");
  const [open, setOpen] = useState(false);
  const [preview, setPreview] = useState<Doc | null>(null);
  const [busy, setBusy] = useState(false);
  const [form, setForm] = useState({
    partyId:
      type.includes("purchase") || type === "purchases"
        ? seedSuppliers[0].id
        : seedCustomers[0].id,
    warehouseId: "w1",
    productId: seedProducts[0].id,
    quantity: 1,
    unitPrice: seedProducts[0].sellingPrice,
    discountPercent: 0,
    dueAt: "2026-08-05",
    notes: "",
  });
  const { data, refetch } = useQuery({
    queryKey: ["documents", type, demoMode],
    queryFn: async () => (await api.get(cfg.endpoint)).data,
    enabled: !demoMode,
    initialData: demoMode ? cfg.demo : undefined,
  });
  const customerQuery = useQuery({
    queryKey: ["document-customers", demoMode],
    queryFn: async () => (await api.get("/customers")).data,
    enabled: !demoMode,
    initialData: demoMode ? seedCustomers : undefined,
  });
  const supplierQuery = useQuery({
    queryKey: ["document-suppliers", demoMode],
    queryFn: async () => (await api.get("/suppliers")).data,
    enabled: !demoMode,
    initialData: demoMode ? seedSuppliers : undefined,
  });
  const productQuery = useQuery({
    queryKey: ["document-products", demoMode],
    queryFn: async () =>
      (await api.get("/products", { params: { pageSize: 100 } })).data.items,
    enabled: !demoMode,
    initialData: demoMode ? seedProducts : undefined,
  });
  const warehouseQuery = useQuery({
    queryKey: ["document-warehouses", demoMode],
    queryFn: async () => (await api.get("/warehouses")).data,
    enabled: !demoMode,
    initialData: demoMode
      ? [
          { id: "w1", name: "Magazina Qendrore" },
          { id: "w2", name: "Showroom & Depo" },
        ]
      : undefined,
  });
  const customers: PartyOption[] = customerQuery.data ?? [];
  const suppliers: PartyOption[] = supplierQuery.data ?? [];
  const catalog: ProductOption[] = productQuery.data ?? [];
  const warehouses: WarehouseOption[] = warehouseQuery.data ?? [];
  const demoCustomers = customers;
  const demoSuppliers = suppliers;
  const demoProducts = catalog;
  const rows = useMemo(
    () =>
      ((Array.isArray(data) ? data : []) as Doc[]).filter((x) =>
        JSON.stringify(x).toLowerCase().includes(search.toLowerCase()),
      ),
    [data, search],
  );
  useEffect(() => {
    const parties = isPurchase ? suppliers : customers;
    if (
      parties.length &&
      !parties.some((x: { id: string }) => x.id === form.partyId)
    )
      setForm((x) => ({ ...x, partyId: parties[0].id }));
    if (
      catalog.length &&
      !catalog.some((x: { id: string }) => x.id === form.productId)
    )
      setForm((x) => ({
        ...x,
        productId: catalog[0].id,
        unitPrice: Number(
          isPurchase ? catalog[0].purchasePrice : catalog[0].sellingPrice,
        ),
      }));
    if (
      warehouses.length &&
      !warehouses.some((x: { id: string }) => x.id === form.warehouseId)
    )
      setForm((x) => ({ ...x, warehouseId: warehouses[0].id }));
  }, [
    customers,
    suppliers,
    catalog,
    warehouses,
    isPurchase,
    form.partyId,
    form.productId,
    form.warehouseId,
  ]);
  const columns: Column<Doc>[] = isPurchase
    ? [
        {
          key: "number",
          label: "NR. POROSISË",
          render: (x) => <code className="doc-number">{String(x.number)}</code>,
        },
        { key: "supplier", label: "FURNITORI" },
        {
          key: "createdAt",
          label: "DATA",
          render: (x) => shortDate(String(x.createdAt)),
        },
        {
          key: "expectedDeliveryDate",
          label: "PRITET MË",
          render: (x) => shortDate(String(x.expectedDeliveryDate)),
        },
        {
          key: "total",
          label: "TOTALI",
          align: "right",
          render: (x) => <strong>{money(Number(x.total))}</strong>,
        },
        {
          key: "balance",
          label: "DETYRIMI",
          align: "right",
          render: (x) => money(Number(x.balance)),
        },
        {
          key: "status",
          label: "STATUSI",
          render: (x) => <StatusBadge value={String(x.status)} />,
        },
        {
          key: "actions",
          label: "",
          render: (x) => (
            <button className="icon-btn" onClick={() => setPreview(x)}>
              <MoreHorizontal />
            </button>
          ),
        },
      ]
    : [
        {
          key: "number",
          label: isInvoice ? "FATURA" : "DOKUMENTI",
          render: (x) => <code className="doc-number">{String(x.number)}</code>,
        },
        { key: "customer", label: "KLIENTI" },
        {
          key: "createdAt",
          label: "DATA",
          render: (x) => shortDate(String(x.issuedAt ?? x.createdAt)),
        },
        {
          key: "dueAt",
          label: "AFATI",
          render: (x) => shortDate(String(x.dueAt ?? x.validUntil ?? "")),
        },
        {
          key: "total",
          label: "TOTALI",
          align: "right",
          render: (x) => <strong>{money(Number(x.total))}</strong>,
        },
        ...(isInvoice
          ? [
              {
                key: "remaining",
                label: "MBETUR",
                align: "right" as const,
                render: (x: Doc) => (
                  <strong
                    className={
                      Number(x.remaining ?? 0) > 0 ? "red-text" : "positive"
                    }
                  >
                    {money(Number(x.remaining ?? 0))}
                  </strong>
                ),
              },
            ]
          : []),
        {
          key: "status",
          label: "STATUSI",
          render: (x) => <StatusBadge value={String(x.status)} />,
        },
        {
          key: "actions",
          label: "",
          render: (x) => (
            <div className="inline-actions">
              <button className="icon-btn" onClick={() => setPreview(x)}>
                <Eye size={17} />
              </button>
              <button className="icon-btn">
                <MoreHorizontal size={17} />
              </button>
            </div>
          ),
        },
      ];
  const total = rows.reduce((a, x) => a + Number(x.total ?? 0), 0);
  const submit = async (e: FormEvent) => {
    e.preventDefault();
    setBusy(true);
    const body = isPurchase
      ? {
          supplierId: form.partyId,
          warehouseId: form.warehouseId,
          items: [
            {
              productId: form.productId,
              quantity: form.quantity,
              unitPrice: form.unitPrice,
              discountPercent: form.discountPercent,
              vatPercent: 18,
            },
          ],
          notes: form.notes,
        }
      : isInvoice
        ? {
            customerId: form.partyId,
            warehouseId: form.warehouseId,
            items: [
              {
                productId: form.productId,
                quantity: form.quantity,
                unitPrice: form.unitPrice,
                discountPercent: form.discountPercent,
                vatPercent: 18,
              },
            ],
            dueAt: form.dueAt,
            notes: form.notes,
            issue: true,
          }
        : {
            customerId: form.partyId,
            warehouseId: form.warehouseId,
            items: [
              {
                productId: form.productId,
                quantity: form.quantity,
                unitPrice: form.unitPrice,
                discountPercent: form.discountPercent,
                vatPercent: 18,
              },
            ],
            notes: form.notes,
          };
    try {
      if (!demoMode) await api.post(cfg.endpoint, body);
      toast.success(
        demoMode
          ? `${cfg.button} demo u krijua.`
          : `${cfg.button} u krijua me sukses.`,
      );
      setOpen(false);
      refetch();
    } catch (err) {
      toast.error(errorMessage(err));
    } finally {
      setBusy(false);
    }
  };
  return (
    <>
      <PageHeader
        eyebrow={cfg.eyebrow}
        title={cfg.title}
        description={cfg.description}
        actions={
          <>
            <button className="btn btn-ghost">
              <Download size={17} /> Eksporto
            </button>
            <button className="btn btn-primary" onClick={() => setOpen(true)}>
              <Plus size={18} /> {cfg.button}
            </button>
          </>
        }
      />
      <div className="document-metrics">
        <div className="panel">
          <span>Vlera totale</span>
          <strong>{money(total)}</strong>
          <small>{rows.length} dokumente</small>
        </div>
        <div className="panel">
          <span>Në pritje</span>
          <strong>
            {
              rows.filter(
                (x) =>
                  !["Paid", "Invoiced", "Received", "ACCEPTED"].includes(
                    String(x.status),
                  ),
              ).length
            }
          </strong>
          <small>Kërkojnë veprim</small>
        </div>
        <div className="panel">
          <span>
            {isPurchase ? "Detyrim ndaj furnitorëve" : "Për t’u arkëtuar"}
          </span>
          <strong>
            {money(
              rows.reduce(
                (a, x) => a + Number(x.remaining ?? x.balance ?? 0),
                0,
              ),
            )}
          </strong>
          <small>Gjendja aktuale</small>
        </div>
      </div>
      <section className="panel list-panel">
        <div className="table-toolbar">
          <SearchBox
            value={search}
            onChange={setSearch}
            placeholder="Kërko sipas numrit ose partnerit…"
          />
          <div className="toolbar-actions">
            <button className="btn btn-ghost">
              <Calendar size={17} /> Ky muaj <ChevronDown size={15} />
            </button>
            <select>
              <option>Të gjitha statuset</option>
              <option>Në pritje</option>
              <option>Paguar</option>
            </select>
          </div>
        </div>
        <DataTable columns={columns} rows={rows} />
      </section>
      <Modal
        open={open}
        onClose={() => setOpen(false)}
        title={cfg.button}
        description={
          isPurchase
            ? "Krijoni porosinë për furnitorin e zgjedhur."
            : "Krijoni dokument dhe llogaritni automatikisht TVSH-në."
        }
        wide
      >
        <form className="modal-form" onSubmit={submit}>
          <div className="form-grid two">
            <label className="field">
              <span>{isPurchase ? "Furnitori" : "Klienti"} *</span>
              <select
                value={form.partyId}
                onChange={(e) => setForm({ ...form, partyId: e.target.value })}
              >
                {(isPurchase ? demoSuppliers : demoCustomers).map((x) => (
                  <option value={x.id} key={x.id}>
                    {x.name}
                  </option>
                ))}
              </select>
            </label>
            <label className="field">
              <span>Magazina *</span>
              <select
                value={form.warehouseId}
                onChange={(e) =>
                  setForm({ ...form, warehouseId: e.target.value })
                }
              >
                <option value="">Zgjidh magazinën</option>
                {warehouses.map((warehouse) => (
                  <option key={warehouse.id} value={warehouse.id}>
                    {warehouse.name}
                  </option>
                ))}
              </select>
            </label>
            {!isPurchase && (
              <label className="field">
                <span>Afati i pagesës</span>
                <input
                  type="date"
                  value={form.dueAt}
                  onChange={(e) => setForm({ ...form, dueAt: e.target.value })}
                />
              </label>
            )}
          </div>
          <div className="line-editor">
            <div className="line-head">
              <strong>Artikujt</strong>
              <button type="button">
                <Plus /> Shto rresht
              </button>
            </div>
            <div className="line-grid labels">
              <span>PRODUKTI</span>
              <span>SASIA</span>
              <span>ÇMIMI</span>
              <span>ZBRITJA</span>
              <span>TOTALI</span>
              <span />
            </div>
            <div className="line-grid">
              <select
                value={form.productId}
                onChange={(e) => {
                  const p = demoProducts.find((x) => x.id === e.target.value)!;
                  setForm({
                    ...form,
                    productId: p.id,
                    unitPrice: isPurchase ? p.purchasePrice : p.sellingPrice,
                  });
                }}
              >
                {demoProducts.map((p) => (
                  <option value={p.id} key={p.id}>
                    {p.name}
                  </option>
                ))}
              </select>
              <input
                type="number"
                min="0.001"
                value={form.quantity}
                onChange={(e) =>
                  setForm({ ...form, quantity: Number(e.target.value) })
                }
              />
              <input
                type="number"
                min="0"
                step="0.01"
                value={form.unitPrice}
                onChange={(e) =>
                  setForm({ ...form, unitPrice: Number(e.target.value) })
                }
              />
              <input
                type="number"
                min="0"
                max="100"
                value={form.discountPercent}
                onChange={(e) =>
                  setForm({ ...form, discountPercent: Number(e.target.value) })
                }
              />
              <strong>
                {money(
                  form.quantity *
                    form.unitPrice *
                    (1 - form.discountPercent / 100) *
                    1.18,
                )}
              </strong>
              <button type="button">
                <X />
              </button>
            </div>
          </div>
          <div className="doc-form-bottom">
            <label className="field">
              <span>Shënime</span>
              <textarea
                rows={3}
                value={form.notes}
                onChange={(e) => setForm({ ...form, notes: e.target.value })}
              />
            </label>
            <div className="doc-totals">
              <div>
                <span>Nëntotali</span>
                <strong>{money(form.quantity * form.unitPrice)}</strong>
              </div>
              <div>
                <span>Zbritja</span>
                <strong>
                  −{" "}
                  {money(
                    (form.quantity * form.unitPrice * form.discountPercent) /
                      100,
                  )}
                </strong>
              </div>
              <div>
                <span>TVSH 18%</span>
                <strong>
                  {money(
                    form.quantity *
                      form.unitPrice *
                      (1 - form.discountPercent / 100) *
                      0.18,
                  )}
                </strong>
              </div>
              <div className="grand-total">
                <span>Totali</span>
                <strong>
                  {money(
                    form.quantity *
                      form.unitPrice *
                      (1 - form.discountPercent / 100) *
                      1.18,
                  )}
                </strong>
              </div>
            </div>
          </div>
          <div className="modal-actions">
            <button
              type="button"
              className="btn btn-ghost"
              onClick={() => setOpen(false)}
            >
              Ruaj si draft
            </button>
            <button className="btn btn-primary" disabled={busy}>
              <CheckCircle2 size={17} />{" "}
              {busy ? "Duke krijuar…" : "Konfirmo dhe krijo"}
            </button>
          </div>
        </form>
      </Modal>
      <Modal
        open={!!preview}
        onClose={() => setPreview(null)}
        title="Pamja e dokumentit"
        wide
      >
        {preview && (
          <div className="invoice-preview">
            <div className="invoice-brand">
              <div className="brand-symbol">
                <span>B</span>
                <span>G</span>
              </div>
              <div>
                <strong>BLINI GROUP</strong>
                <small>COMPANY SH.P.K</small>
              </div>
              <div className="invoice-title">
                <span>FATURË</span>
                <strong>{String(preview.number)}</strong>
              </div>
            </div>
            <div className="invoice-meta">
              <div>
                <small>FATURUAR PËR</small>
                <strong>{String(preview.customer ?? preview.supplier)}</strong>
                <span>DEMO</span>
              </div>
              <div>
                <p>
                  <span>Data</span>
                  <strong>
                    {shortDate(String(preview.issuedAt ?? preview.createdAt))}
                  </strong>
                </p>
                <p>
                  <span>Afati</span>
                  <strong>
                    {shortDate(
                      String(preview.dueAt ?? preview.expectedDeliveryDate),
                    )}
                  </strong>
                </p>
              </div>
            </div>
            <table>
              <thead>
                <tr>
                  <th>PRODUKTI</th>
                  <th>SASIA</th>
                  <th>ÇMIMI</th>
                  <th>TVSH</th>
                  <th>TOTALI</th>
                </tr>
              </thead>
              <tbody>
                <tr>
                  <td>Produkte sipas dokumentit</td>
                  <td>1</td>
                  <td>{money(Number(preview.total) / 1.18)}</td>
                  <td>18%</td>
                  <td>{money(Number(preview.total))}</td>
                </tr>
              </tbody>
            </table>
            <div className="invoice-total">
              <span>TOTALI PËR PAGESË</span>
              <strong>{money(Number(preview.total))}</strong>
            </div>
            <div className="invoice-sign">
              <div>Klienti / Nënshkrimi</div>
              <div>Blini Group / Nënshkrimi</div>
            </div>
            <div className="invoice-contact">
              demo@example.com
            </div>
          </div>
        )}
        <div className="modal-actions">
          <button className="btn btn-ghost" onClick={() => window.print()}>
            <Printer size={17} /> Printo
          </button>
          <button className="btn btn-ghost">
            <Send size={17} /> Dërgo me email
          </button>
          <button className="btn btn-primary">
            <Download size={17} /> Shkarko PDF
          </button>
        </div>
      </Modal>
    </>
  );
}
