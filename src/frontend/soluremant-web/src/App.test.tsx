import { describe, expect, it } from 'vitest'
import { render, screen } from '@testing-library/react'
import { calculatePreview, canManage, EstimateSummary } from './App'

describe('estimate preview', () => {
  it('matches the acceptance scenario totals', () => {
    const totals = calculatePreview({
      laborCost: 500,
      transportationCost: 28,
      materialCost: 640,
      toolCost: 160,
      otherExpensesCost: 100,
      overheadPercentage: 0.05,
      fixedOverhead: 50,
      profitPercentage: 0.20,
      taxPercentage: 0.18,
      pricingMethod: 1,
    })

    expect(totals.directCost).toBe(1428)
    expect(totals.finalPrice).toBe(2193.95)
  })

  it('renders customer and internal totals separately', () => {
    const totals = calculatePreview({
      laborCost: 100,
      transportationCost: 0,
      materialCost: 0,
      toolCost: 0,
      otherExpensesCost: 0,
      overheadPercentage: 0,
      fixedOverhead: 0,
      profitPercentage: 0.2,
      taxPercentage: 0,
      pricingMethod: 1,
    })

    render(<EstimateSummary totals={totals} />)

    expect(screen.getByText('Resumen interno')).toBeInTheDocument()
    expect(screen.getByText('Precio para cliente')).toBeInTheDocument()
    expect(screen.getAllByText(/S\/\s*120/)).toHaveLength(2)
  })
})

describe('role permissions', () => {
  it('allows writes only for manager and administrator roles', () => {
    expect(canManage(['Viewer'])).toBe(false)
    expect(canManage([])).toBe(false)
    expect(canManage(['Manager'])).toBe(true)
    expect(canManage(['Administrator'])).toBe(true)
  })
})
