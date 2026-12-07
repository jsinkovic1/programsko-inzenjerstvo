import { describe, expect, test } from 'vitest'
import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import BoatCard from './BoatCard.jsx'
import { plovila } from '../test/handlers.js'

describe('BoatCard', () => {
  test('FE-01: prikazuje podatke plovila i naziv luke', () => {
    render(<MemoryRouter><BoatCard boat={plovila[0]} harborName="ACI marina Split" /></MemoryRouter>)

    expect(screen.getByText('Morska Vila')).toBeInTheDocument()
    expect(screen.getByText('ACI marina Split')).toBeInTheDocument()
    expect(screen.getByText(/1200 €/)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Rezerviraj' })).toBeInTheDocument()
  })
})