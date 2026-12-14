import { describe, expect, test, vi } from 'vitest'
import { fireEvent, render, screen } from '@testing-library/react'
import RangeSlider from './RangeSlider.jsx'

// Obojeni dio klizača između ručica; njegov položaj računa se iz vrijednosti ručica
const ispuna = (container) => container.querySelector('.range-slider-fill').style.transform

describe('RangeSlider', () => {
  // Raniji bug: upisana cijena veća od najveće (ili negativna) odvela je ispunu izvan stranice.
  // Preglednik sam ograniči položaj ručice, ali ispunu računa komponenta, pa se provjerava ispuna.
  test.each([
    ['ispod minimuma i iznad maksimuma', -50, 500],
    ['prazan unos (NaN)', Number.NaN, Number.NaN],
  ])('FE-03: vrijednost izvan raspona ne pomiče ispunu izvan klizača (%s)', (_opis, niza, visa) => {
    // Arrange + Act
    const { container } = render(<RangeSlider min={0} max={100} valueLow={niza} valueHigh={visa} />)

    // Assert: ispuna počinje na lijevom rubu (0 %) i nije šira od klizača (scale ≤ 1)
    const transform = ispuna(container)
    expect(transform).toMatch(/^translate\(0%(, 0px)?\)/) // jsdom zapis „0%, 0px” skraćuje u „0%”
    const sirina = Number(transform.match(/scale\(([-\d.e]+)(?:, 1)?\)/)[1]) // „scale(1, 1)” jsdom zapisuje kao „scale(1)”
    expect(sirina).toBeGreaterThanOrEqual(0)
    expect(sirina).toBeLessThanOrEqual(1)
  })

  test('FE-04: povlačenje ručice mišem preko druge šalje vrijednosti uvijek uzlazno', () => {
    // Arrange: ručice na 20 i 60; roditelj zadaje vrijednosti (kao Details.jsx)
    const onChange = vi.fn()
    render(<RangeSlider min={0} max={100} valueLow={20} valueHigh={60} onChange={onChange} />)
    const [donja, gornja] = screen.getAllByRole('slider')
    // Povlačenje mišem: vrijednost se mijenja, a roditelju se javlja kad se tipka miša otpusti
    const povuci = (rucica, vrijednost) => {
      fireEvent.change(rucica, { target: { value: String(vrijednost) } })
      fireEvent.mouseUp(rucica)
    }

    // Postavi početne vrijednosti 20 i 60
    povuci(donja, 20)
    povuci(gornja, 60)

    // Ručice se pri susretu smiju zamijeniti (60, 80) ili gurati (80, 80); u oba slučaja
    // donja granica nije veća od gornje, a povučena vrijednost je jedna od granica.
    const zadnjiPar = () => onChange.mock.lastCall
    const uzlazno = ([niza, visa]) => niza <= visa

    // Act + Assert: donja ručica povučena iznad gornje
    povuci(donja, 80)
    expect(uzlazno(zadnjiPar())).toBe(true)
    expect(zadnjiPar()[1]).toBe(80)

    // Act + Assert: gornja ručica povučena ispod donje
    povuci(gornja, 10)
    expect(uzlazno(zadnjiPar())).toBe(true)
    expect(zadnjiPar()[0]).toBe(10)
  })
})
