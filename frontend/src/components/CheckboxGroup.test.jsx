import { describe, expect, test, vi } from 'vitest'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import CheckboxGroup from './CheckboxGroup.jsx'

describe('CheckboxGroup', () => {
  test('FE-05: označavanje i odznačavanje šalje točan popis odabranih opcija', async () => {
    // Arrange
    const korisnik = userEvent.setup()
    const onChange = vi.fn()
    render(<CheckboxGroup options={['Jedrilica', 'Katamaran', 'Gulet']} onChange={onChange} />)
    const [jedrilica, , gulet] = screen.getAllByRole('checkbox')

    // Act: označi dvije opcije, zatim odznači prvu
    await korisnik.click(jedrilica)
    await korisnik.click(gulet)
    await korisnik.click(jedrilica)

    // Assert: odabrana je samo „Gulet”; Details.jsx taj popis šalje kao vesselTypes
    expect(onChange).toHaveBeenCalledTimes(3)
    expect(onChange).toHaveBeenLastCalledWith(['Gulet'])
    expect(jedrilica).not.toBeChecked()
    expect(gulet).toBeChecked()
  })
})
