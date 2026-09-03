import './index.css'
import {
  Alert, AppBar, Autocomplete, Box, Button, Chip, CircularProgress, Container, Dialog, DialogActions, DialogContent, DialogTitle, Divider, Drawer, FormControl, IconButton, InputLabel,
  MenuItem, Paper, Select, Stack, Table, TableBody, TableCell, TableHead, TablePagination, TableRow, TableSortLabel, TextField, Toolbar,
  Typography,
} from '@mui/material'
import { QueryClient, QueryClientProvider, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { CalendarDays, Calculator, ChevronLeft, ChevronRight, FileText, Hammer, Home, LogOut, Menu as MenuIcon, Package, Pencil, Plus, Printer, Trash2, Users, Wrench, X } from 'lucide-react'
import { Children, useEffect, useMemo, useState, type ReactNode } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { Navigate, NavLink, Route, BrowserRouter as Router, Routes, useNavigate, useParams } from 'react-router-dom'
import { z } from 'zod'
import { api, list, type EstimateDetail, type EstimateListItem, type Material, type Project, type Tool, type Worker } from './api/client'
import { AuthProvider, useAuth } from './auth/AuthProvider'
import { currency, t } from './i18n/es-PE'

const queryClient = new QueryClient()
const drawerWidth = 248

export type EstimatePreviewInput = {
  laborCost: number
  transportationCost: number
  materialCost: number
  toolCost: number
  otherExpensesCost: number
  overheadPercentage: number
  fixedOverhead: number
  profitPercentage: number
  taxPercentage: number
  pricingMethod: 1 | 2
}

export function calculatePreview(input: EstimatePreviewInput) {
  const round = (value: number) => Math.round((value + Number.EPSILON) * 100) / 100
  const directCost = round(input.laborCost + input.transportationCost + input.materialCost + input.toolCost + input.otherExpensesCost)
  const overheadAmount = round(input.fixedOverhead + directCost * input.overheadPercentage)
  const costBeforeProfit = round(directCost + overheadAmount)
  const preTaxSellingPrice = input.pricingMethod === 1
    ? round(costBeforeProfit * (1 + input.profitPercentage))
    : round(costBeforeProfit / (1 - input.profitPercentage))
  const expectedProfit = round(preTaxSellingPrice - costBeforeProfit)
  const taxAmount = round(preTaxSellingPrice * input.taxPercentage)
  const finalPrice = round(preTaxSellingPrice + taxAmount)
  return { directCost, overheadAmount, costBeforeProfit, expectedProfit, preTaxSellingPrice, taxAmount, finalPrice }
}

type SortDirection = 'asc' | 'desc'
type SortValue = string | number | Date | null | undefined
type TableColumn<TItem> = readonly [label: string, render: (item: TItem) => string, sortValue?: (item: TItem) => SortValue]
type FormValue = string | number
type EntityField<TPayload extends Record<string, FormValue>> = { key: keyof TPayload; label: string; options?: Array<readonly [FormValue, string]>; kind?: 'date' }
type EntityDialogMode = 'new' | 'view' | 'edit'
type EntityEditorConfig<TItem extends { id: string }, TPayload extends Record<string, FormValue>> = {
  path: string
  queryKey: string
  defaults: TPayload
  fields: Array<EntityField<TPayload>>
  fromItem: (item: TItem) => TPayload
  toRequest?: (payload: TPayload) => unknown
}

export function canManage(roles: string[]) {
  return roles.includes('Administrator') || roles.includes('Manager')
}

function compareSortValues(left: SortValue, right: SortValue) {
  const leftValue = left instanceof Date ? left.getTime() : left
  const rightValue = right instanceof Date ? right.getTime() : right
  if (typeof leftValue === 'number' && typeof rightValue === 'number') return leftValue - rightValue
  return String(leftValue ?? '').localeCompare(String(rightValue ?? ''), 'es', { numeric: true, sensitivity: 'base' })
}

const peruDateFormatter = new Intl.DateTimeFormat('es-PE', {
  day: '2-digit',
  month: '2-digit',
  year: 'numeric',
})

function formatPeruDate(value?: string | null) {
  if (!value) return ''
  const match = /^(\d{4})-(\d{2})-(\d{2})/.exec(value)
  if (!match) return value
  return peruDateFormatter.format(new Date(Number(match[1]), Number(match[2]) - 1, Number(match[3])))
}

function dateToIso(date: Date) {
  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}

function parseIsoDate(value?: string | null) {
  if (!value) return null
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value)
  if (!match) return null
  const date = new Date(Number(match[1]), Number(match[2]) - 1, Number(match[3]))
  return dateToIso(date) === value ? date : null
}

function parsePeruDate(value: string) {
  const match = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(value)
  if (!match) return null
  const date = new Date(Number(match[3]), Number(match[2]) - 1, Number(match[1]))
  return date.getDate() === Number(match[1]) && date.getMonth() === Number(match[2]) - 1 && date.getFullYear() === Number(match[3])
    ? dateToIso(date)
    : null
}

function normalizePeruDateInput(value: string) {
  const digits = value.replace(/\D/g, '').slice(0, 8)
  if (digits.length <= 2) return digits
  if (digits.length <= 4) return `${digits.slice(0, 2)}/${digits.slice(2)}`
  return `${digits.slice(0, 2)}/${digits.slice(2, 4)}/${digits.slice(4)}`
}

function monthLabel(date: Date) {
  return new Intl.DateTimeFormat('es-PE', { month: 'long', year: 'numeric' }).format(date)
}

function calendarDays(month: Date) {
  const first = new Date(month.getFullYear(), month.getMonth(), 1)
  const leadingEmptyDays = (first.getDay() + 6) % 7
  const daysInMonth = new Date(month.getFullYear(), month.getMonth() + 1, 0).getDate()
  return [
    ...Array.from({ length: leadingEmptyDays }, () => null),
    ...Array.from({ length: daysInMonth }, (_, index) => new Date(month.getFullYear(), month.getMonth(), index + 1)),
  ]
}

function useTableState<TItem>(items: TItem[], columns: ReadonlyArray<TableColumn<TItem>>, initialSortIndex = 0) {
  const [sortIndex, setSortIndex] = useState(initialSortIndex)
  const [sortDirection, setSortDirection] = useState<SortDirection>('asc')
  const [page, setPage] = useState(0)
  const [rowsPerPage, setRowsPerPage] = useState(5)
  const activeSortIndex = Math.min(sortIndex, Math.max(columns.length - 1, 0))
  const pageCount = Math.max(Math.ceil(items.length / rowsPerPage), 1)
  const effectivePage = Math.min(page, pageCount - 1)
  const sortedItems = useMemo(() => {
    const column = columns[activeSortIndex]
    if (!column) return items
    return [...items].sort((left, right) => {
      const leftValue = column[2]?.(left) ?? column[1](left)
      const rightValue = column[2]?.(right) ?? column[1](right)
      const result = compareSortValues(leftValue, rightValue)
      return sortDirection === 'asc' ? result : -result
    })
  }, [activeSortIndex, columns, items, sortDirection])
  const pagedItems = sortedItems.slice(effectivePage * rowsPerPage, effectivePage * rowsPerPage + rowsPerPage)

  function sortBy(index: number) {
    if (index === activeSortIndex) {
      setSortDirection(sortDirection === 'asc' ? 'desc' : 'asc')
    } else {
      setSortIndex(index)
      setSortDirection('asc')
    }
    setPage(0)
  }

  return { activeSortIndex, effectivePage, pagedItems, rowsPerPage, setPage, setRowsPerPage, setSortIndex, setSortDirection, sortBy, sortDirection }
}

function AppShell() {
  const auth = useAuth()
  const [mobileNavOpen, setMobileNavOpen] = useState(false)
  if (auth.loading) return <Box className="center"><CircularProgress /></Box>
  if (!auth.authenticated) return <Login />
  if (!auth.roles.some(role => role === 'Administrator' || role === 'Manager' || role === 'Viewer')) return <PendingAccess />

  const links = [
    [t.dashboard, '/', Home],
    [t.customers, '/clientes', Users],
    [t.workers, '/trabajadores', Hammer],
    [t.materials, '/materiales', Package],
    [t.tools, '/herramientas', Wrench],
    [t.projects, '/proyectos', FileText],
    [t.estimates, '/presupuestos', Calculator],
  ] as const

  const navigation = (
    <>
      <Toolbar className="drawer-spacer">
        <Box sx={{ display: { xs: 'flex', md: 'none' }, justifyContent: 'flex-end', width: '100%' }}>
          <IconButton aria-label="Cerrar navegacion" onClick={() => setMobileNavOpen(false)}>
            <X size={20} />
          </IconButton>
        </Box>
      </Toolbar>
      <Box className="brand-panel">
        <div className="brand-mark">S</div>
        <div>
          <Typography sx={{ fontWeight: 800 }}>Soluremant</Typography>
          <Typography variant="body2" color="text.secondary">Chorrillos, Lima</Typography>
        </div>
      </Box>
      <Stack component="nav" sx={{ p: 1 }}>
        {links.map(([label, href, Icon]) => (
          <NavLink key={href} to={href} onClick={() => setMobileNavOpen(false)} className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
            <Icon size={19} /> {label}
          </NavLink>
        ))}
      </Stack>
    </>
  )

  return (
    <Box className="layout">
      <AppBar position="fixed" color="inherit" elevation={0} className="topbar">
        <Toolbar className="topbar-toolbar">
          <IconButton className="mobile-menu-button" aria-label="Abrir navegacion" onClick={() => setMobileNavOpen(true)}>
            <MenuIcon size={21} />
          </IconButton>
          <Typography variant="h6" className="app-title" sx={{ flexGrow: 1, fontWeight: 800 }}>{t.appName}</Typography>
          {!auth.roles.includes('Manager') && !auth.roles.includes('Administrator') && <Chip size="small" label={t.roleReadOnly} />}
          <Button className="logout-button" startIcon={<LogOut size={18} />} onClick={auth.logout}>{t.logout}</Button>
        </Toolbar>
      </AppBar>
      <Drawer className="desktop-drawer" variant="permanent" sx={{ width: drawerWidth, '& .MuiDrawer-paper': { width: drawerWidth, boxSizing: 'border-box' } }}>
        {navigation}
      </Drawer>
      <Drawer className="mobile-drawer" variant="temporary" open={mobileNavOpen} onClose={() => setMobileNavOpen(false)} ModalProps={{ keepMounted: true }} sx={{ '& .MuiDrawer-paper': { width: 'min(86vw, 320px)', boxSizing: 'border-box' } }}>
        {navigation}
      </Drawer>
      <Box component="main" className="content">
        <Toolbar />
        <Container maxWidth="xl" sx={{ py: { xs: 2, sm: 3 }, px: { xs: 1.5, sm: 3 } }}>
          <Routes>
            <Route path="/" element={<Dashboard />} />
            <Route path="/clientes" element={<CustomersPage />} />
            <Route path="/trabajadores" element={<WorkersPage />} />
            <Route path="/materiales" element={<MaterialsPage />} />
            <Route path="/herramientas" element={<ToolsPage />} />
            <Route path="/proyectos" element={<ProjectsPage />} />
            <Route path="/presupuestos" element={<EstimatesPage />} />
            <Route path="/presupuestos/nuevo" element={canManage(auth.roles) ? <EstimateBuilder /> : <ForbiddenAccess />} />
            <Route path="/presupuestos/:id" element={<EstimateDetailPage />} />
            <Route path="*" element={<Navigate to="/" replace />} />
          </Routes>
        </Container>
      </Box>
    </Box>
  )
}

function PendingAccess() {
  const auth = useAuth()
  return (
    <Box className="login-page">
      <Paper className="login-card">
        <div className="brand-mark large">S</div>
        <Typography variant="h4" sx={{ fontWeight: 900 }}>{t.appName}</Typography>
        <Alert severity="warning">Tu cuenta fue registrada, pero aun no tiene permisos en Soluremant. Un administrador debe asignarte un rol.</Alert>
        <Button className="logout-button" startIcon={<LogOut size={18} />} onClick={auth.logout}>{t.logout}</Button>
      </Paper>
    </Box>
  )
}

function ForbiddenAccess() {
  return <Page title="Acceso restringido">
    <Alert severity="warning">Tu rol actual permite consultar informacion, pero no crear, editar ni eliminar registros.</Alert>
  </Page>
}

function Login() {
  const auth = useAuth()
  return (
    <Box className="login-page">
      <Paper className="login-card">
        <div className="brand-mark large">S</div>
        <Typography variant="h4" sx={{ fontWeight: 900 }}>{t.appName}</Typography>
        <Typography color="text.secondary">Gestion de costos y presupuestos para servicios generales.</Typography>
        {auth.error && <Alert severity="error">{auth.error}</Alert>}
        <Button variant="contained" size="large" onClick={auth.login}>{t.login}</Button>
      </Paper>
    </Box>
  )
}

function Dashboard() {
  const dashboard = useQuery({ queryKey: ['dashboard'], queryFn: list.dashboard })
  if (dashboard.isLoading) return <Page title={t.dashboard}><CircularProgress /></Page>
  if (dashboard.isError || !dashboard.data) return <Page title={t.dashboard}><ErrorBox error={dashboard.error} /></Page>
  return <Page title={t.dashboard}>
    <Stack spacing={3}>
      <Box className="metric-grid">
        <Metric label="Proyectos activos" value={dashboard.data.activeProjects} />
        <Metric label="Presupuestos borrador" value={dashboard.data.draftEstimates} />
        <Metric label="Presupuestos enviados" value={dashboard.data.sentEstimates} />
      </Box>
      <Paper className="panel"><Typography variant="h6">Recientes</Typography><EstimateTable estimates={dashboard.data.recentEstimates} /></Paper>
    </Stack>
  </Page>
}

function CatalogList<TItem extends { id: string }, TPayload extends Record<string, FormValue>>(props: { title: string; queryKey: string; queryFn: () => Promise<{ items: TItem[] }>; columns: Array<TableColumn<TItem>>; editor: EntityEditorConfig<TItem, TPayload> }) {
  const auth = useAuth()
  const query = useQuery({ queryKey: [props.queryKey], queryFn: props.queryFn })
  const qc = useQueryClient()
  const [dialog, setDialog] = useState<{ mode: EntityDialogMode; item?: TItem } | null>(null)
  const userCanManage = canManage(auth.roles)
  const deleteMutation = useMutation({
    mutationFn: (item: TItem) => api<void>(`${props.editor.path}/${item.id}`, { method: 'DELETE' }),
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: [props.queryKey] })
    },
  })
  return <Page title={props.title} action={userCanManage ? <Button variant="contained" startIcon={<Plus size={18} />} onClick={() => setDialog({ mode: 'new' })}>Nuevo</Button> : undefined}>
    <Paper className="panel list-panel">
      {query.isLoading ? <CircularProgress /> : query.isError || !query.data ? <ErrorBox error={query.error} /> : (
        <DataTable
          items={query.data.items}
          columns={props.columns}
          onView={item => setDialog({ mode: 'view', item })}
          actions={userCanManage ? item => <RowActions
            onEdit={() => setDialog({ mode: 'edit', item })}
            onDelete={() => {
              if (window.confirm("Eliminar este registro?")) deleteMutation.mutate(item)
            }}
            deleting={deleteMutation.isPending}
          /> : undefined}
        />
      )}
    </Paper>
    {dialog && (dialog.mode === 'view' || userCanManage) && <EntityDialog
      key={`${dialog.mode}-${dialog.item?.id ?? 'new'}`}
      mode={dialog.mode}
      item={dialog.item}
      editor={props.editor}
      onClose={() => setDialog(null)}
    />}
  </Page>
}

function CustomersPage() {
  return <CatalogList title={t.customers} queryKey="customers" queryFn={list.customers} columns={[
    ['Nombre', x => x.displayName],
    ['Documento', x => x.documentNumber ?? '-'],
    ['Telefono', x => x.telephone ?? '-'],
  ]} editor={{
    path: '/api/v1/customers',
    queryKey: 'customers',
    defaults: { type: 2, displayName: '', documentNumber: '', email: '', telephone: '', address: '', notes: '' },
    fields: [
      { key: 'displayName', label: 'Nombre' },
      { key: 'documentNumber', label: 'DNI/RUC' },
      { key: 'email', label: 'Email' },
      { key: 'telephone', label: 'Telefono' },
      { key: 'address', label: 'Direccion' },
    ],
    fromItem: item => ({ type: item.type, displayName: item.displayName, documentNumber: item.documentNumber ?? '', email: item.email ?? '', telephone: item.telephone ?? '', address: item.address ?? '', notes: item.notes ?? '' }),
  }} />
}

function WorkersPage() {
  return <CatalogList title={t.workers} queryKey="workers" queryFn={list.workers} columns={[
    ['Nombre', x => x.name],
    ['Especialidad', x => x.specialty],
    ['Tarifa', x => `${currency.format(x.defaultHourlyCost)}/h ${currency.format(x.defaultDailyCost)}/dia`, x => x.defaultDailyCost],
  ]} editor={{
    path: '/api/v1/workers',
    queryKey: 'workers',
    defaults: { name: '', specialty: '', defaultPaymentBasis: 1, defaultHourlyCost: 25, defaultDailyCost: 150, defaultTransportationMode: 1, defaultTransportationFare: 8, telephone: '', notes: '' },
    fields: [
      { key: 'name', label: 'Nombre' },
      { key: 'specialty', label: 'Especialidad' },
      { key: 'defaultHourlyCost', label: 'Costo hora' },
      { key: 'defaultDailyCost', label: 'Costo dia' },
      { key: 'defaultTransportationFare', label: 'Movilidad' },
    ],
    fromItem: item => ({ name: item.name, specialty: item.specialty, defaultPaymentBasis: item.defaultPaymentBasis, defaultHourlyCost: item.defaultHourlyCost, defaultDailyCost: item.defaultDailyCost, defaultTransportationMode: item.defaultTransportationMode, defaultTransportationFare: item.defaultTransportationFare, telephone: item.telephone ?? '', notes: item.notes ?? '' }),
  }} />
}

function MaterialsPage() {
  return <CatalogList title={t.materials} queryKey="materials" queryFn={list.materials} columns={[
    ['Nombre', x => x.name],
    ['Unidad', x => x.unitOfMeasure],
    ['Costo', x => currency.format(x.defaultUnitCost), x => x.defaultUnitCost],
  ]} editor={{
    path: '/api/v1/materials',
    queryKey: 'materials',
    defaults: { name: '', unitOfMeasure: 'unidad', defaultUnitCost: 0, description: '', preferredSupplier: '', notes: '' },
    fields: [
      { key: 'name', label: 'Nombre' },
      { key: 'unitOfMeasure', label: 'Unidad' },
      { key: 'defaultUnitCost', label: 'Costo unitario' },
    ],
    fromItem: item => ({ name: item.name, unitOfMeasure: item.unitOfMeasure, defaultUnitCost: item.defaultUnitCost, description: item.description ?? '', preferredSupplier: item.preferredSupplier ?? '', notes: item.notes ?? '' }),
  }} />
}

function ToolsPage() {
  return <CatalogList title={t.tools} queryKey="tools" queryFn={list.tools} columns={[
    ['Nombre', x => x.name],
    ['Cantidad', x => String(x.quantityAvailable), x => x.quantityAvailable],
    ['Costo dia', x => currency.format(x.defaultDailyCost), x => x.defaultDailyCost],
  ]} editor={{
    path: '/api/v1/tools',
    queryKey: 'tools',
    defaults: { name: '', ownershipType: 1, defaultCostMethod: 2, defaultHourlyCost: 0, defaultDailyCost: 0, defaultFixedCost: 0, quantityAvailable: 1, description: '', purchaseCost: 0, notes: '' },
    fields: [
      { key: 'name', label: 'Nombre' },
      { key: 'defaultDailyCost', label: 'Costo por dia' },
      { key: 'quantityAvailable', label: 'Cantidad' },
    ],
    fromItem: item => ({ name: item.name, ownershipType: item.ownershipType, defaultCostMethod: item.defaultCostMethod, defaultHourlyCost: item.defaultHourlyCost, defaultDailyCost: item.defaultDailyCost, defaultFixedCost: item.defaultFixedCost, quantityAvailable: item.quantityAvailable, description: item.description ?? '', purchaseCost: item.purchaseCost ?? 0, notes: item.notes ?? '' }),
  }} />
}

function ProjectsPage() {
  const customers = useQuery({ queryKey: ['customers'], queryFn: list.customers })
  return <CatalogList<Project, { name: string; customerId: string; description: string; location: string; plannedStartDate: string; plannedEndDate: string; status: number; notes: string }>
    title={t.projects}
    queryKey="projects"
    queryFn={list.projects}
    columns={[['Numero', x => x.projectNumber], ['Nombre', x => x.name], ['Cliente', x => x.customer], ['Ubicacion', x => x.location ?? '-']]}
    editor={{
      path: '/api/v1/projects',
      queryKey: 'projects',
      defaults: { name: '', customerId: '', description: '', location: '', plannedStartDate: '', plannedEndDate: '', status: 1, notes: '' },
      fields: [
        { key: 'name', label: 'Nombre' },
        { key: 'customerId', label: 'Cliente', options: customers.data?.items.map(customer => [customer.id, customer.displayName] as const) ?? [] },
        { key: 'location', label: 'Ubicacion' },
        { key: 'plannedStartDate', label: 'Fecha inicial', kind: 'date' },
        { key: 'plannedEndDate', label: 'Fecha final', kind: 'date' },
        { key: 'status', label: 'Estado', options: [[1, 'Borrador'], [2, 'Planificado'], [3, 'En progreso'], [4, 'Completado'], [5, 'Cancelado']] },
      ],
      fromItem: item => ({ name: item.name, customerId: item.customerId, description: item.description ?? '', location: item.location ?? '', plannedStartDate: item.plannedStartDate ?? '', plannedEndDate: item.plannedEndDate ?? '', status: item.status, notes: item.notes ?? '' }),
      toRequest: payload => ({ ...payload, plannedStartDate: payload.plannedStartDate || null, plannedEndDate: payload.plannedEndDate || null }),
    }}
  />
}

function EstimatesPage() {
  const auth = useAuth()
  const query = useQuery({ queryKey: ['estimates'], queryFn: list.estimates })
  return <Page title={t.estimates} action={canManage(auth.roles) ? <Button component={NavLink} to="/presupuestos/nuevo" variant="contained" startIcon={<Calculator size={18} />}>Nuevo</Button> : undefined}>
    <Paper className="panel">{query.isLoading ? <CircularProgress /> : query.isError || !query.data ? <ErrorBox error={query.error} /> : <EstimateTable estimates={query.data.items} />}</Paper>
  </Page>
}

const estimateSchema = z.object({
  customerId: z.string().min(1),
  title: z.string().min(3),
  validUntil: z.string().optional(),
  overheadPercentage: z.coerce.number().min(0),
  fixedOverhead: z.coerce.number().min(0),
  profitPercentage: z.coerce.number().min(0).max(99),
  taxPercentage: z.coerce.number().min(0).max(100),
  pricingMethod: z.coerce.number().pipe(z.union([z.literal(1), z.literal(2)])),
})
type EstimateForm = z.infer<typeof estimateSchema>
type LaborDraftLine = { worker: Worker; quantity: number; transportQuantity: number }
type MaterialDraftLine = { material: Material; quantity: number }
type ToolDraftLine = { tool: Tool; quantity: number; usageQuantity: number }

function workerRate(worker: Worker) {
  return worker.defaultPaymentBasis === 1 ? worker.defaultHourlyCost : worker.defaultDailyCost
}

function workerUnit(worker: Worker) {
  return worker.defaultPaymentBasis === 1 ? 'horas' : 'dias'
}

function toolRate(tool: Tool) {
  if (tool.defaultCostMethod === 1) return tool.defaultHourlyCost
  if (tool.defaultCostMethod === 2) return tool.defaultDailyCost
  return tool.defaultFixedCost
}

function toolUnit(tool: Tool) {
  if (tool.defaultCostMethod === 1) return 'horas'
  if (tool.defaultCostMethod === 2) return 'dias'
  return 'usos'
}

function nonNegativeNumber(value: string) {
  const next = Number(value)
  return Number.isFinite(next) && next >= 0 ? next : 0
}

function EstimateBuilder() {
  const auth = useAuth()
  const navigate = useNavigate()
  const qc = useQueryClient()
  const customers = useQuery({ queryKey: ['customers'], queryFn: list.customers })
  const workers = useQuery({ queryKey: ['workers'], queryFn: list.workers })
  const materials = useQuery({ queryKey: ['materials'], queryFn: list.materials })
  const tools = useQuery({ queryKey: ['tools'], queryFn: list.tools })
  const [laborWorkerId, setLaborWorkerId] = useState('')
  const [materialId, setMaterialId] = useState('')
  const [toolId, setToolId] = useState('')
  const [laborLines, setLaborLines] = useState<LaborDraftLine[]>([])
  const [materialLines, setMaterialLines] = useState<MaterialDraftLine[]>([])
  const [toolLines, setToolLines] = useState<ToolDraftLine[]>([])
  const [otherCost, setOtherCost] = useState(100)

  const form = useForm<EstimateForm>({
    defaultValues: { customerId: '', title: 'Presupuesto de mantenimiento', validUntil: '', pricingMethod: 1, overheadPercentage: 5, fixedOverhead: 50, profitPercentage: 20, taxPercentage: 0 },
  })
  const values = form.watch()
  const preview = useMemo(() => {
    const laborCost = laborLines.reduce((s, x) => s + x.quantity * workerRate(x.worker), 0)
    const transportationCost = laborLines.reduce((s, x) => s + x.transportQuantity * x.worker.defaultTransportationFare, 0)
    const materialCost = materialLines.reduce((s, x) => s + x.quantity * x.material.defaultUnitCost, 0)
    const toolCost = toolLines.reduce((s, x) => s + x.quantity * x.usageQuantity * toolRate(x.tool), 0)
    return calculatePreview({
      laborCost, transportationCost, materialCost, toolCost, otherExpensesCost: otherCost,
      fixedOverhead: Number(values.fixedOverhead) || 0,
      overheadPercentage: (Number(values.overheadPercentage) || 0) / 100,
      profitPercentage: (Number(values.profitPercentage) || 0) / 100,
      taxPercentage: (Number(values.taxPercentage) || 0) / 100,
      pricingMethod: values.pricingMethod,
    })
  }, [laborLines, materialLines, otherCost, toolLines, values.fixedOverhead, values.overheadPercentage, values.pricingMethod, values.profitPercentage, values.taxPercentage])

  const mutation = useMutation({
    mutationFn: (payload: EstimateForm) => api<EstimateDetail>('/api/v1/estimates', {
      method: 'POST',
      body: JSON.stringify({
        customerId: payload.customerId,
        projectId: null,
        title: payload.title,
        description: '',
        validUntil: payload.validUntil || null,
        pricingMethod: payload.pricingMethod,
        profitPercentage: payload.profitPercentage / 100,
        overheadPercentage: payload.overheadPercentage / 100,
        fixedOverhead: payload.fixedOverhead,
        taxPercentage: payload.taxPercentage / 100,
        notesForCustomer: '',
        internalNotes: '',
        laborLines: laborLines.map(x => ({ workerId: x.worker.id, rateBasis: x.worker.defaultPaymentBasis, quantity: x.quantity, costRate: null, transportationMode: null, transportationUnitCost: null, transportationQuantity: x.transportQuantity, notes: '' })),
        materialLines: materialLines.map(x => ({ materialId: x.material.id, quantity: x.quantity, unitCost: null, notes: '' })),
        toolLines: toolLines.map(x => ({ toolId: x.tool.id, costMethod: null, quantity: x.quantity, usageQuantity: x.usageQuantity, usageRate: null, notes: '' })),
        otherExpenseLines: otherCost > 0 ? [{ description: 'Otros gastos', quantity: 1, unitCost: otherCost, notes: '' }] : [],
      }),
    }),
    onSuccess: async (created) => {
      await qc.invalidateQueries({ queryKey: ['estimates'] })
      navigate(`/presupuestos/${created.id}`)
    },
  })

  if (!canManage(auth.roles)) return <ForbiddenAccess />

  const busy = customers.isLoading || workers.isLoading || materials.isLoading || tools.isLoading
  const updateLaborLine = (index: number, changes: Partial<LaborDraftLine>) => setLaborLines(lines => lines.map((line, current) => current === index ? { ...line, ...changes } : line))
  const updateMaterialLine = (index: number, changes: Partial<MaterialDraftLine>) => setMaterialLines(lines => lines.map((line, current) => current === index ? { ...line, ...changes } : line))
  const updateToolLine = (index: number, changes: Partial<ToolDraftLine>) => setToolLines(lines => lines.map((line, current) => current === index ? { ...line, ...changes } : line))

  return <Page title={t.estimateBuilder}>
    {busy ? <CircularProgress /> : (
      <Box component="form" onSubmit={form.handleSubmit(data => {
        const parsed = estimateSchema.safeParse(data)
        if (parsed.success) mutation.mutate(parsed.data)
      })} className="builder-grid">
        <Paper className="panel">
          <Stack spacing={2}>
            <Controller name="customerId" control={form.control} render={({ field, fieldState }) => (
              <FormControl error={!!fieldState.error}><InputLabel>{t.customer}</InputLabel><Select label={t.customer} {...field}>{customers.data?.items.map(c => <MenuItem key={c.id} value={c.id}>{c.displayName}</MenuItem>)}</Select></FormControl>
            )} />
            <TextField label={t.title} {...form.register('title')} error={!!form.formState.errors.title} helperText={form.formState.errors.title?.message} />
            <PeruvianDateField label="Valido hasta" value={values.validUntil ?? ''} onChange={value => form.setValue('validUntil', value)} />
            <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
              <TextField label="% gastos" type="number" {...form.register('overheadPercentage')} />
              <TextField label="Gasto fijo" type="number" {...form.register('fixedOverhead')} />
              <TextField label="% ganancia" type="number" {...form.register('profitPercentage')} />
              <TextField label="% impuesto" type="number" {...form.register('taxPercentage')} />
            </Stack>
            <Controller name="pricingMethod" control={form.control} render={({ field }) => (
              <FormControl><InputLabel>Metodo</InputLabel><Select label="Metodo" {...field}><MenuItem value={1}>Markup</MenuItem><MenuItem value={2}>Margen objetivo</MenuItem></Select></FormControl>
            )} />
            <Divider />
            <LineAdder title={t.labor} value={laborWorkerId} onChange={setLaborWorkerId} options={workers.data?.items.map(x => [x.id, `${x.name} - ${x.specialty}`] as const) ?? []} onAdd={() => {
              const worker = workers.data?.items.find(x => x.id === laborWorkerId)
              if (worker) {
                setLaborLines([...laborLines, { worker, quantity: worker.defaultPaymentBasis === 1 ? 8 : 1, transportQuantity: 1 }])
                setLaborWorkerId('')
              }
            }} />
            <BudgetLineSection title={`Trabajadores agregados (${laborLines.length})`} emptyText="Todavia no agregaste trabajadores.">
              {laborLines.map((line, index) => (
                <Box className="budget-line-row" key={`${line.worker.id}-${index}`}>
                  <SearchableSelect className="line-select" label="Trabajador" size="small" value={line.worker.id} options={workers.data?.items.map(worker => [worker.id, `${worker.name} - ${worker.specialty}`] as const) ?? []} onChange={value => {
                    const worker = workers.data?.items.find(x => x.id === value)
                    if (worker) updateLaborLine(index, { worker })
                  }} />
                  <Box className="budget-line-fields">
                    <TextField size="small" label={workerUnit(line.worker)} type="number" value={line.quantity} onChange={event => updateLaborLine(index, { quantity: nonNegativeNumber(event.target.value) })} />
                    <TextField size="small" label="Viajes" type="number" value={line.transportQuantity} onChange={event => updateLaborLine(index, { transportQuantity: nonNegativeNumber(event.target.value) })} />
                  </Box>
                  <LineSubtotal details={`${currency.format(workerRate(line.worker))}/${workerUnit(line.worker)} + ${currency.format(line.worker.defaultTransportationFare)}/viaje`} value={line.quantity * workerRate(line.worker) + line.transportQuantity * line.worker.defaultTransportationFare} />
                  <IconButton className="line-remove-button" aria-label="Quitar trabajador" title="Quitar trabajador" color="error" onClick={() => setLaborLines(lines => lines.filter((_, current) => current !== index))}>
                    <Trash2 size={18} />
                  </IconButton>
                </Box>
              ))}
            </BudgetLineSection>
            <LineAdder title={t.materials} value={materialId} onChange={setMaterialId} options={materials.data?.items.map(x => [x.id, `${x.name} (${currency.format(x.defaultUnitCost)})`] as const) ?? []} onAdd={() => {
              const material = materials.data?.items.find(x => x.id === materialId)
              if (material) {
                setMaterialLines([...materialLines, { material, quantity: 1 }])
                setMaterialId('')
              }
            }} />
            <BudgetLineSection title={`Materiales agregados (${materialLines.length})`} emptyText="Todavia no agregaste materiales.">
              {materialLines.map((line, index) => (
                <Box className="budget-line-row" key={`${line.material.id}-${index}`}>
                  <SearchableSelect className="line-select" label="Material" size="small" value={line.material.id} options={materials.data?.items.map(material => [material.id, `${material.name} (${currency.format(material.defaultUnitCost)})`] as const) ?? []} onChange={value => {
                      const material = materials.data?.items.find(x => x.id === value)
                      if (material) updateMaterialLine(index, { material })
                    }} />
                  <Box className="budget-line-fields">
                    <TextField size="small" label={`Cantidad (${line.material.unitOfMeasure})`} type="number" value={line.quantity} onChange={event => updateMaterialLine(index, { quantity: nonNegativeNumber(event.target.value) })} />
                  </Box>
                  <LineSubtotal details={`${currency.format(line.material.defaultUnitCost)}/${line.material.unitOfMeasure}`} value={line.quantity * line.material.defaultUnitCost} />
                  <IconButton className="line-remove-button" aria-label="Quitar material" title="Quitar material" color="error" onClick={() => setMaterialLines(lines => lines.filter((_, current) => current !== index))}>
                    <Trash2 size={18} />
                  </IconButton>
                </Box>
              ))}
            </BudgetLineSection>
            <LineAdder title={t.tools} value={toolId} onChange={setToolId} options={tools.data?.items.map(x => [x.id, `${x.name} (${currency.format(toolRate(x))}/${toolUnit(x)})`] as const) ?? []} onAdd={() => {
              const tool = tools.data?.items.find(x => x.id === toolId)
              if (tool) {
                setToolLines([...toolLines, { tool, quantity: 1, usageQuantity: 1 }])
                setToolId('')
              }
            }} />
            <BudgetLineSection title={`Herramientas agregadas (${toolLines.length})`} emptyText="Todavia no agregaste herramientas.">
              {toolLines.map((line, index) => (
                <Box className="budget-line-row" key={`${line.tool.id}-${index}`}>
                  <SearchableSelect className="line-select" label="Herramienta" size="small" value={line.tool.id} options={tools.data?.items.map(tool => [tool.id, `${tool.name} (${currency.format(toolRate(tool))}/${toolUnit(tool)})`] as const) ?? []} onChange={value => {
                      const tool = tools.data?.items.find(x => x.id === value)
                      if (tool) updateToolLine(index, { tool })
                    }} />
                  <Box className="budget-line-fields">
                    <TextField size="small" label="Cantidad" type="number" value={line.quantity} onChange={event => updateToolLine(index, { quantity: nonNegativeNumber(event.target.value) })} />
                    <TextField size="small" label={toolUnit(line.tool)} type="number" value={line.usageQuantity} onChange={event => updateToolLine(index, { usageQuantity: nonNegativeNumber(event.target.value) })} />
                  </Box>
                  <LineSubtotal details={`${currency.format(toolRate(line.tool))}/${toolUnit(line.tool)}`} value={line.quantity * line.usageQuantity * toolRate(line.tool)} />
                  <IconButton className="line-remove-button" aria-label="Quitar herramienta" title="Quitar herramienta" color="error" onClick={() => setToolLines(lines => lines.filter((_, current) => current !== index))}>
                    <Trash2 size={18} />
                  </IconButton>
                </Box>
              ))}
            </BudgetLineSection>
            <TextField label={t.other} type="number" value={otherCost} onChange={e => setOtherCost(Number(e.target.value))} />
            {mutation.isError && <ErrorBox error={mutation.error} />}
            <Button type="submit" variant="contained" size="large" disabled={mutation.isPending}>{t.create}</Button>
          </Stack>
        </Paper>
        <EstimateSummary totals={preview} />
      </Box>
    )}
  </Page>
}

function EstimateDetailPage() {
  const { id } = useParams()
  const query = useQuery({ queryKey: ['estimate', id], queryFn: () => list.estimate(id ?? ''), enabled: !!id })
  return <Page title={t.estimates} action={<Button className="page-action-button" startIcon={<Printer size={18} />} onClick={() => window.print()}>{t.print}</Button>}>
    {query.isLoading ? <CircularProgress /> : query.isError || !query.data ? <ErrorBox error={query.error} /> : <PrintableEstimate estimate={query.data} />}
  </Page>
}

export function EstimateSummary({ totals }: { totals: ReturnType<typeof calculatePreview> }) {
  return <Paper className="panel summary-panel">
    <Typography variant="h6">{t.internalSummary}</Typography>
    <SummaryRow label={t.directCost} value={totals.directCost} />
    <SummaryRow label={t.overhead} value={totals.overheadAmount} />
    <SummaryRow label={t.profit} value={totals.expectedProfit} />
    <Divider />
    <Typography variant="h6">{t.customerSummary}</Typography>
    <SummaryRow label="Subtotal" value={totals.preTaxSellingPrice} />
    <SummaryRow label={t.taxes} value={totals.taxAmount} />
    <SummaryRow label={t.finalPrice} value={totals.finalPrice} strong />
  </Paper>
}

function PrintableEstimate({ estimate }: { estimate: EstimateDetail }) {
  return <Paper className="print-sheet">
    <Stack className="print-header">
      <div><Typography className="print-brand" variant="h4" sx={{ fontWeight: 900 }}>Soluremant</Typography><Typography>Servicios generales - Chorrillos, Lima</Typography></div>
      <div className="print-meta"><Typography variant="h6">{estimate.estimateNumber}</Typography><Typography>Revision {estimate.revision}</Typography></div>
    </Stack>
    <Divider sx={{ my: 2 }} />
    <h2 className="print-title">{estimate.title}</h2>
    <Typography color="text.secondary">{estimate.customer}</Typography>
    {estimate.validUntil && <Typography color="text.secondary">Valido hasta: {formatPeruDate(estimate.validUntil)}</Typography>}
    <DataTable items={[...estimate.laborLines.map(x => ({ d: x.workerNameSnapshot, q: x.quantity, u: 'servicio', a: x.laborCost + x.transportationCost })), ...estimate.materialLines.map(x => ({ d: x.nameSnapshot, q: x.quantity, u: x.unitSnapshot, a: x.totalCost })), ...estimate.toolLines.map(x => ({ d: x.nameSnapshot, q: x.usageQuantity, u: 'uso', a: x.totalCost })), ...estimate.otherExpenseLines.map(x => ({ d: x.description, q: x.quantity, u: 'servicio', a: x.totalCost }))]} columns={[['Descripcion', x => x.d], ['Cantidad', x => String(x.q), x => x.q], ['Unidad', x => x.u], ['Importe', x => currency.format(x.a), x => x.a]]} />
    <Box className="print-total"><Typography>Total</Typography><Typography variant="h4">{currency.format(estimate.finalPrice)}</Typography></Box>
  </Paper>
}

function RowActions({ onEdit, onDelete, deleting }: { onEdit: () => void; onDelete: () => void; deleting: boolean }) {
  return <Stack className="row-actions" direction="row" spacing={0.5} sx={{ justifyContent: 'flex-end' }}>
    <IconButton aria-label="Editar" title="Editar" size="small" onClick={onEdit}>
      <Pencil size={17} />
    </IconButton>
    <IconButton aria-label="Eliminar" title="Eliminar" size="small" color="error" onClick={onDelete} disabled={deleting}>
      <Trash2 size={17} />
    </IconButton>
  </Stack>
}

function EntityDialog<TItem extends { id: string }, TPayload extends Record<string, FormValue>>(props: { mode: EntityDialogMode; item?: TItem; editor: EntityEditorConfig<TItem, TPayload>; onClose: () => void }) {
  const qc = useQueryClient()
  const [payload, setPayload] = useState<TPayload>(() => props.item ? props.editor.fromItem(props.item) : props.editor.defaults)
  const readOnly = props.mode === 'view'
  const title = props.mode === 'new' ? 'Nuevo' : props.mode === 'edit' ? 'Editar' : 'Ver'
  const mutation = useMutation({
    mutationFn: () => api(props.mode === 'new' ? props.editor.path : `${props.editor.path}/${props.item!.id}`, {
      method: props.mode === 'new' ? 'POST' : 'PUT',
      body: JSON.stringify(props.editor.toRequest?.(payload) ?? payload),
    }),
    onSuccess: async () => {
      props.onClose()
      await qc.invalidateQueries({ queryKey: [props.editor.queryKey] })
    },
  })
  return <Dialog open onClose={props.onClose} fullWidth maxWidth="sm">
    <DialogTitle>{title}</DialogTitle>
    <DialogContent>
      <Stack spacing={2} sx={{ pt: 1 }}>
        {props.editor.fields.map(field => (
          field.options ? (
            <FormControl key={String(field.key)} disabled={readOnly}>
              <InputLabel>{field.label}</InputLabel>
              <Select label={field.label} value={payload[field.key]} onChange={event => setPayload({ ...payload, [field.key]: event.target.value as TPayload[typeof field.key] })}>
                {field.options.map(([value, label]) => <MenuItem key={String(value)} value={value}>{label}</MenuItem>)}
              </Select>
            </FormControl>
          ) : field.kind === 'date' ? (
            <PeruvianDateField
              key={String(field.key)}
              label={field.label}
              value={String(payload[field.key] ?? '')}
              disabled={readOnly}
              onChange={value => setPayload({ ...payload, [field.key]: value as TPayload[typeof field.key] })}
            />
          ) : (
            <TextField
              key={String(field.key)}
              label={field.label}
              value={payload[field.key]}
              type={typeof payload[field.key] === 'number' ? 'number' : 'text'}
              disabled={readOnly}
              onChange={event => setPayload({ ...payload, [field.key]: typeof payload[field.key] === 'number' ? Number(event.target.value) : event.target.value })}
            />
          )
        ))}
        {mutation.isError && <ErrorBox error={mutation.error} />}
      </Stack>
    </DialogContent>
    <DialogActions>
      <Button onClick={props.onClose}>{readOnly ? 'Cerrar' : 'Cancelar'}</Button>
      {!readOnly && <Button variant="contained" onClick={() => mutation.mutate()} disabled={mutation.isPending}>Guardar</Button>}
    </DialogActions>
  </Dialog>
}

function Page({ title, action, children }: { title: string; action?: React.ReactNode; children: React.ReactNode }) {
  return <Stack spacing={{ xs: 2, sm: 3 }}>
    <Stack className="page-header">
      <Typography className="page-title" variant="h4" sx={{ fontWeight: 900 }}>{title}</Typography>
      {action && <Box className="page-action">{action}</Box>}
    </Stack>
    {children}
  </Stack>
}

function DataTable<TItem>({ items, columns, actions, onView }: { items: TItem[]; columns: Array<TableColumn<TItem>>; actions?: (item: TItem) => React.ReactNode; onView?: (item: TItem) => void }) {
  const table = useTableState(items, columns)
  if (!items.length) return <Typography color="text.secondary">{t.empty}</Typography>
  return <>
    <MobileTableControls
      columns={columns}
      sortIndex={table.activeSortIndex}
      sortDirection={table.sortDirection}
      onSortIndex={index => table.sortBy(index)}
      onToggleDirection={() => table.setSortDirection(table.sortDirection === 'asc' ? 'desc' : 'asc')}
    />
    <Box className="table-wrap">
      <Table size="small"><TableHead><TableRow>{columns.map(([label], index) => (
        <TableCell key={label} sortDirection={table.activeSortIndex === index ? table.sortDirection : false}>
          <TableSortLabel active={table.activeSortIndex === index} direction={table.activeSortIndex === index ? table.sortDirection : 'asc'} onClick={() => table.sortBy(index)}>
            {label}
          </TableSortLabel>
        </TableCell>
      ))}{actions && <TableCell align="right">Acciones</TableCell>}</TableRow></TableHead><TableBody>{table.pagedItems.map((item, index) => <TableRow key={index}>{columns.map(([label, render], columnIndex) => <TableCell key={label}>{columnIndex === 0 && onView ? <button className="table-link" type="button" onClick={() => onView(item)}>{render(item)}</button> : render(item)}</TableCell>)}{actions && <TableCell align="right">{actions(item)}</TableCell>}</TableRow>)}</TableBody></Table>
    </Box>
    <Stack className="mobile-list" spacing={1.25}>
      {table.pagedItems.map((item, index) => (
        <Paper key={index} className="mobile-row">
          {columns.map(([label, render], columnIndex) => (
            <Box key={label} className={columnIndex === 0 ? 'mobile-row-main' : 'mobile-row-field'}>
              <span>{label}</span>
              <strong>{columnIndex === 0 && onView ? <button className="table-link" type="button" onClick={() => onView(item)}>{render(item)}</button> : render(item)}</strong>
            </Box>
          ))}
          {actions && <Box className="mobile-row-actions">{actions(item)}</Box>}
        </Paper>
      ))}
    </Stack>
    <TablePagination
      className="table-pagination"
      component="div"
      count={items.length}
      page={table.effectivePage}
      rowsPerPage={table.rowsPerPage}
      rowsPerPageOptions={[5, 10, 25]}
      labelRowsPerPage="Filas"
      labelDisplayedRows={({ from, to, count }) => `${from}-${to} de ${count}`}
      onPageChange={(_, page) => table.setPage(page)}
      onRowsPerPageChange={event => {
        table.setRowsPerPage(Number(event.target.value))
        table.setPage(0)
      }}
    />
  </>
}

function MobileTableControls<TItem>(props: { columns: ReadonlyArray<TableColumn<TItem>>; sortIndex: number; sortDirection: SortDirection; onSortIndex: (index: number) => void; onToggleDirection: () => void }) {
  return <Box className="mobile-table-controls">
    <FormControl size="small" fullWidth>
      <InputLabel>Ordenar</InputLabel>
      <Select label="Ordenar" value={props.sortIndex} onChange={event => props.onSortIndex(Number(event.target.value))}>
        {props.columns.map(([label], index) => <MenuItem key={label} value={index}>{label}</MenuItem>)}
      </Select>
    </FormControl>
    <Button variant="outlined" onClick={props.onToggleDirection}>{props.sortDirection === 'asc' ? 'Asc' : 'Desc'}</Button>
  </Box>
}

function EstimateTable({ estimates }: { estimates: EstimateListItem[] }) {
  const columns: Array<TableColumn<EstimateListItem>> = [
    ['Numero', x => x.estimateNumber],
    [t.title, x => x.title],
    [t.customer, x => x.customer],
    [t.cost, x => currency.format(x.directCost), x => x.directCost],
    [t.sale, x => currency.format(x.finalPrice), x => x.finalPrice],
  ]
  const table = useTableState(estimates, columns, 0)
  if (!estimates.length) return <Typography color="text.secondary">{t.empty}</Typography>
  return <>
    <MobileTableControls
      columns={columns}
      sortIndex={table.activeSortIndex}
      sortDirection={table.sortDirection}
      onSortIndex={index => table.sortBy(index)}
      onToggleDirection={() => table.setSortDirection(table.sortDirection === 'asc' ? 'desc' : 'asc')}
    />
    <Box className="table-wrap">
      <Table size="small"><TableHead><TableRow>{columns.map(([label], index) => (
        <TableCell key={label} sortDirection={table.activeSortIndex === index ? table.sortDirection : false}>
          <TableSortLabel active={table.activeSortIndex === index} direction={table.activeSortIndex === index ? table.sortDirection : 'asc'} onClick={() => table.sortBy(index)}>
            {label}
          </TableSortLabel>
        </TableCell>
      ))}</TableRow></TableHead><TableBody>{table.pagedItems.map(e => <TableRow key={e.id}><TableCell><NavLink className="table-link" to={`/presupuestos/${e.id}`}>{e.estimateNumber}</NavLink></TableCell><TableCell>{e.title}</TableCell><TableCell>{e.customer}</TableCell><TableCell>{currency.format(e.directCost)}</TableCell><TableCell>{currency.format(e.finalPrice)}</TableCell></TableRow>)}</TableBody></Table>
    </Box>
    <Stack className="mobile-list" spacing={1.25}>
      {table.pagedItems.map(e => (
        <Paper key={e.id} className="mobile-row estimate-mobile-row">
          <Box className="mobile-row-main"><span><NavLink className="table-link" to={`/presupuestos/${e.id}`}>{e.estimateNumber}</NavLink></span><strong>{e.title}</strong></Box>
          <Box className="mobile-row-field"><span>{t.customer}</span><strong>{e.customer}</strong></Box>
          <Box className="mobile-row-split">
            <Box><span>{t.cost}</span><strong>{currency.format(e.directCost)}</strong></Box>
            <Box><span>{t.sale}</span><strong>{currency.format(e.finalPrice)}</strong></Box>
          </Box>
        </Paper>
      ))}
    </Stack>
    <TablePagination
      className="table-pagination"
      component="div"
      count={estimates.length}
      page={table.effectivePage}
      rowsPerPage={table.rowsPerPage}
      rowsPerPageOptions={[5, 10, 25]}
      labelRowsPerPage="Filas"
      labelDisplayedRows={({ from, to, count }) => `${from}-${to} de ${count}`}
      onPageChange={(_, page) => table.setPage(page)}
      onRowsPerPageChange={event => {
        table.setRowsPerPage(Number(event.target.value))
        table.setPage(0)
      }}
    />
  </>
}

function LineAdder(props: { title: string; value: string; options: ReadonlyArray<readonly [string, string]>; onChange: (value: string) => void; onAdd: () => void }) {
  return <Stack className="line-adder" direction={{ xs: 'column', sm: 'row' }} spacing={1} sx={{ alignItems: { xs: 'stretch', sm: 'center' } }}>
    <SearchableSelect label={props.title} value={props.value} options={props.options} onChange={props.onChange} />
    <Button variant="outlined" onClick={props.onAdd} disabled={!props.value}>Agregar</Button>
  </Stack>
}

function SearchableSelect(props: { label: string; value: string; options: ReadonlyArray<readonly [string, string]>; onChange: (value: string) => void; className?: string; size?: 'small' | 'medium' }) {
  const selected = props.options.find(([id]) => id === props.value) ?? null
  return <Autocomplete
    className={props.className}
    fullWidth
    options={[...props.options]}
    value={selected}
    getOptionLabel={option => option[1]}
    isOptionEqualToValue={(option, value) => option[0] === value[0]}
    noOptionsText="Sin resultados"
    clearText="Limpiar"
    openText="Abrir"
    closeText="Cerrar"
    onChange={(_, option) => props.onChange(option?.[0] ?? '')}
    renderInput={params => <TextField {...params} label={props.label} size={props.size} />}
  />
}

function PeruvianDateField(props: { label: string; value: string; onChange: (value: string) => void; disabled?: boolean; size?: 'small' | 'medium' }) {
  const selectedDate = parseIsoDate(props.value)
  const [displayValue, setDisplayValue] = useState(formatPeruDate(props.value))
  const [calendarOpen, setCalendarOpen] = useState(false)
  const [visibleMonth, setVisibleMonth] = useState(selectedDate ?? new Date())
  const invalid = displayValue.length === 10 && !parsePeruDate(displayValue)
  const selectedIso = selectedDate ? dateToIso(selectedDate) : ''
  const todayIso = dateToIso(new Date())

  useEffect(() => {
    setDisplayValue(formatPeruDate(props.value))
    const nextDate = parseIsoDate(props.value)
    if (nextDate) setVisibleMonth(nextDate)
  }, [props.value])

  const selectDate = (date: Date) => {
    props.onChange(dateToIso(date))
    setCalendarOpen(false)
  }

  return <>
    <Box className="date-field">
      <TextField
        label={props.label}
        value={displayValue}
        size={props.size}
        disabled={props.disabled}
        placeholder="dd/mm/aaaa"
        error={invalid}
        helperText={invalid ? 'Fecha invalida' : 'dd/mm/aaaa'}
        slotProps={{ htmlInput: { inputMode: 'numeric', maxLength: 10 } }}
        onChange={event => {
          const normalized = normalizePeruDateInput(event.target.value)
          setDisplayValue(normalized)
          if (!normalized) props.onChange('')
          if (normalized.length === 10) {
            const parsed = parsePeruDate(normalized)
            if (parsed) props.onChange(parsed)
          }
        }}
        onBlur={() => setDisplayValue(formatPeruDate(props.value))}
      />
      <IconButton
        className="date-calendar-button"
        aria-label={`Abrir calendario: ${props.label}`}
        title={`Abrir calendario: ${props.label}`}
        disabled={props.disabled}
        onClick={() => setCalendarOpen(true)}
      >
        <CalendarDays size={20} />
      </IconButton>
    </Box>
    <Dialog open={calendarOpen} onClose={() => setCalendarOpen(false)} maxWidth="xs" fullWidth>
      <DialogTitle>
        <Stack direction="row" spacing={1} sx={{ alignItems: 'center', justifyContent: 'space-between' }}>
          <IconButton aria-label="Mes anterior" title="Mes anterior" onClick={() => setVisibleMonth(new Date(visibleMonth.getFullYear(), visibleMonth.getMonth() - 1, 1))}>
            <ChevronLeft size={20} />
          </IconButton>
          <Typography variant="h6" sx={{ textTransform: 'capitalize' }}>{monthLabel(visibleMonth)}</Typography>
          <IconButton aria-label="Mes siguiente" title="Mes siguiente" onClick={() => setVisibleMonth(new Date(visibleMonth.getFullYear(), visibleMonth.getMonth() + 1, 1))}>
            <ChevronRight size={20} />
          </IconButton>
        </Stack>
      </DialogTitle>
      <DialogContent>
        <Box className="calendar-grid calendar-weekdays">
          {['L', 'M', 'M', 'J', 'V', 'S', 'D'].map((day, index) => <span key={`${day}-${index}`}>{day}</span>)}
        </Box>
        <Box className="calendar-grid">
          {calendarDays(visibleMonth).map((date, index) => date ? (
            <button
              className={`calendar-day ${dateToIso(date) === selectedIso ? 'selected' : ''} ${dateToIso(date) === todayIso ? 'today' : ''}`}
              key={dateToIso(date)}
              type="button"
              onClick={() => selectDate(date)}
            >
              {date.getDate()}
            </button>
          ) : <span key={`empty-${index}`} />)}
        </Box>
      </DialogContent>
      <DialogActions>
        <Button onClick={() => {
          props.onChange('')
          setCalendarOpen(false)
        }}>Limpiar</Button>
        <Button onClick={() => setCalendarOpen(false)}>Cancelar</Button>
        <Button variant="contained" onClick={() => selectDate(new Date())}>Hoy</Button>
      </DialogActions>
    </Dialog>
  </>
}

function BudgetLineSection(props: { title: string; emptyText: string; children: ReactNode }) {
  const hasChildren = Children.count(props.children) > 0
  return <Box className="budget-line-section">
    <Typography variant="subtitle2">{props.title}</Typography>
    {hasChildren ? props.children : <Typography className="budget-line-empty" color="text.secondary">{props.emptyText}</Typography>}
  </Box>
}

function LineSubtotal({ details, value }: { details: string; value: number }) {
  return <Box className="line-subtotal">
    <span>{details}</span>
    <strong>{currency.format(value)}</strong>
  </Box>
}

function SummaryRow({ label, value, strong }: { label: string; value: number; strong?: boolean }) {
  return <Box className={`summary-row ${strong ? 'strong' : ''}`}><span>{label}</span><span>{currency.format(value)}</span></Box>
}

function Metric({ label, value }: { label: string; value: number }) {
  return <Paper className="metric"><Typography color="text.secondary">{label}</Typography><Typography variant="h3" sx={{ fontWeight: 900 }}>{value}</Typography></Paper>
}

function ErrorBox({ error }: { error: unknown }) {
  return <Alert severity="error">{error instanceof Error ? error.message : t.networkError}</Alert>
}

export default function App() {
  return <QueryClientProvider client={queryClient}><AuthProvider><Router><AppShell /></Router></AuthProvider></QueryClientProvider>
}
