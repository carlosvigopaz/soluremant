export type PagedResponse<T> = { items: T[]; page: number; pageSize: number; total: number }
export type Customer = { id: string; type: number; displayName: string; documentNumber?: string; email?: string; telephone?: string; address?: string; notes?: string; active: boolean }
export type Worker = { id: string; name: string; specialty: string; defaultPaymentBasis: number; defaultHourlyCost: number; defaultDailyCost: number; defaultTransportationMode: number; defaultTransportationFare: number; telephone?: string; notes?: string; active: boolean }
export type Material = { id: string; name: string; unitOfMeasure: string; defaultUnitCost: number; description?: string; preferredSupplier?: string; notes?: string; active: boolean }
export type Tool = { id: string; name: string; ownershipType: number; defaultCostMethod: number; defaultHourlyCost: number; defaultDailyCost: number; defaultFixedCost: number; quantityAvailable: number; description?: string; purchaseCost?: number; notes?: string; active: boolean }
export type Project = { id: string; projectNumber: string; name: string; customerId: string; customer: string; description?: string; status: number; plannedStartDate?: string; plannedEndDate?: string; location?: string; notes?: string }
export type EstimateListItem = { id: string; estimateNumber: string; revision: number; title: string; customer: string; status: number; directCost: number; finalPrice: number; updatedAt: string }
export type Dashboard = { activeProjects: number; draftEstimates: number; sentEstimates: number; recentEstimates: EstimateListItem[] }
export type EstimateTotals = { laborCost: number; transportationCost: number; materialCost: number; toolCost: number; otherExpensesCost: number; directCost: number; overheadAmount: number; costBeforeProfit: number; expectedProfit: number; preTaxSellingPrice: number; taxAmount: number; finalPrice: number }
export type EstimateDetail = EstimateListItem & EstimateTotals & {
  description?: string
  validUntil?: string
  laborLines: Array<{ workerNameSnapshot: string; quantity: number; costRateSnapshot: number; laborCost: number; transportationCost: number }>
  materialLines: Array<{ nameSnapshot: string; unitSnapshot: string; quantity: number; unitCostSnapshot: number; totalCost: number }>
  toolLines: Array<{ nameSnapshot: string; quantity: number; usageQuantity: number; usageRateSnapshot: number; totalCost: number }>
  otherExpenseLines: Array<{ description: string; quantity: number; unitCost: number; totalCost: number }>
}

const baseUrl = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5000'

export type AccessTokenProvider = () => Promise<string | undefined>
let tokenProvider: AccessTokenProvider = async () => undefined

export function configureTokenProvider(provider: AccessTokenProvider) {
  tokenProvider = provider
}

export async function api<T>(path: string, options: RequestInit = {}): Promise<T> {
  const token = await tokenProvider()
  const headers = new Headers(options.headers)
  headers.set('Content-Type', 'application/json')
  if (token) headers.set('Authorization', `Bearer ${token}`)
  const response = await fetch(`${baseUrl}${path}`, { ...options, headers })
  if (!response.ok) {
    const problem = await response.json().catch(() => undefined) as { detail?: string; title?: string } | undefined
    throw new Error(problem?.detail ?? problem?.title ?? `HTTP ${response.status}`)
  }
  if (response.status === 204) return undefined as T
  return await response.json() as T
}

export const list = {
  dashboard: () => api<Dashboard>('/api/v1/dashboard'),
  customers: () => api<PagedResponse<Customer>>('/api/v1/customers?pageSize=100&active=true'),
  workers: () => api<PagedResponse<Worker>>('/api/v1/workers?pageSize=100&active=true'),
  materials: () => api<PagedResponse<Material>>('/api/v1/materials?pageSize=100&active=true'),
  tools: () => api<PagedResponse<Tool>>('/api/v1/tools?pageSize=100&active=true'),
  projects: () => api<PagedResponse<Project>>('/api/v1/projects?pageSize=100'),
  estimates: () => api<PagedResponse<EstimateListItem>>('/api/v1/estimates?pageSize=100'),
  estimate: (id: string) => api<EstimateDetail>(`/api/v1/estimates/${id}`),
}
