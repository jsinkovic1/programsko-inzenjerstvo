import { useEffect, useState } from "react";
import { DayPicker } from "react-day-picker";
import { format, differenceInCalendarDays, addDays } from "date-fns";
import { hr } from "date-fns/locale";
import "react-day-picker/style.css";
import Accordion from "./Accordion";

function ReservationModal({ pricePerDay, bookedRanges = [], onClose, onConfirm, capacity, oprema, usluge, boatId, mode = "create", initialRange, initialPeople, pocOprema, pocUsluge}) {
    const isEdit = mode === "edit";
    const [range, setRange] = useState(initialRange);
    const [peopleInput, setPeopleInput] = useState(String(initialPeople ?? 1));
    const people = Number(peopleInput);
    const validPeople = Number.isInteger(people) && people >= 1 && people <= capacity;

    const [quantities, setQuantities] = useState(pocOprema ?? {});
    const [mojeUsluge, setMojeUsluge] = useState(pocUsluge ?? []);
    const toggleUsluga = (id) =>
        setMojeUsluge(current =>
            current.includes(id) ? current.filter(x => x !== id) : [...current, id]
    );
    const [totalPrice, setTotalPrice] = useState(null);
    const [priceIsEstimate, setPriceIsEstimate] = useState(false);
    const [priceError, setPriceError] = useState(null);

    //Zatvori s ESC 
    useEffect(() => {
        const handleKey = (e) => e.key === "Escape" && onClose();
        window.addEventListener("keydown", handleKey);
        return () => window.removeEventListener("keydown", handleKey);
    }, [onClose]);
    const from = range?.from;
    const to = range?.to ?? from;
    const days = from ? differenceInCalendarDays(to, from) + 1 : 0;
    useEffect(() => {
        if (!from) {
            //setTotalPrice(null);
            return;
        }

        const controller = new AbortController();

        const timer = setTimeout(async () => {
            const dodatnaoprema = (oprema ?? [])
                .filter(o => (quantities[o.idopreme] ?? 0) > 0)
                .map(o => ({ idopreme: o.idopreme, kolicinaopreme: quantities[o.idopreme] }));

            try {
                const response = await fetch("/api/Reservation/calculateprice", {
                    method: "POST",
                    headers: { "Content-Type": "application/json" },
                    signal: controller.signal,
                    body: JSON.stringify({
                        idplovila: boatId,
                        brojosoba: people,
                        vrijemeod: `${format(from, "yyyy-MM-dd")}T00:00:00`,
                        vrijemedo: `${format(to, "yyyy-MM-dd")}T23:59:59`,
                        dodatnaoprema,
                        dodatneUsluge: mojeUsluge,
                    }),
                });
                if (!response.ok) {
                    setPriceError((await response.text()) || `Greška ${response.status}`);
                    setTotalPrice(null);
                    return;
                }

                setTotalPrice(await response.json());
                setPriceIsEstimate(false);
                setPriceError(null);
            } catch (error) {
                if (error.name === "AbortError") return;

                // Poslužitelj nije dostupan: lokalna procjena po istoj formuli (oprema se plaća po danu)
                const equipmentTotal = (oprema ?? []).reduce(
                    (sum, o) => sum + (quantities[o.idopreme] ?? 0) * o.cijenaNajma * days, 0);
                const servicesTotal = (usluge ?? [])
                    .filter(u => mojeUsluge.includes(u.idusluge))
                    .reduce((sum, u) => sum + u.cijenausluge, 0);

                setTotalPrice(days * pricePerDay + equipmentTotal + servicesTotal);
                setPriceIsEstimate(true);
                setPriceError(null);
            }
        }, 300);

        return () => {
            clearTimeout(timer);
            controller.abort();
        };
    }, [from, to, days, quantities, mojeUsluge, oprema, usluge, boatId, pricePerDay]);

    return (
        // z-[2000] keeps the modal above the Leaflet map
        <div
            className="fixed inset-0 z-[2000] flex items-center justify-center bg-black/50 p-4"
            onClick={onClose}
        >
            <div
                role="dialog"
                aria-modal="true"
                aria-label="Odabir datuma rezervacije"
                className="bg-white text-black rounded-xl shadow-xl p-6 max-w-full max-h-[90vh] overflow-auto"
                onClick={(e) => e.stopPropagation()}
            >
                <h2 className="text-xl font-title font-bold text-navy mb-3">    {isEdit ? "Uredi rezervaciju" : "Odaberite datum"}</h2>

                <DayPicker
                    mode="range"
                    selected={range}
                    onSelect={setRange}
                    defaultMonth={initialRange?.from}
                    numberOfMonths={2}
                    disabled={[{ before: addDays(new Date(), 1) }, ...bookedRanges]}
                    excludeDisabled
                    modifiers={{ booked: bookedRanges }}
                    modifiersClassNames={{ booked: "[&>button]:line-through [&>button]:text-red-500!" }}
                    locale={hr}
                />
                <p className="text-sm text-navy">
                    Preuzimanje plovila je u 10:00 prvog dana, a povrat do 20:00 zadnjeg dana najma.
                </p>
                <label className="flex flex-row items-center gap-2 my-2 font-semibold">
                    Broj osoba (najviše {capacity})
                    <input
                        type="number"
                        min={1}
                        max={capacity}
                        value={peopleInput}
                        onChange={(e) => setPeopleInput(e.target.value)}
                        className="text-input"
                    />
                </label>

                <Accordion header={"Oprema"}>
                    {oprema?.map(o => (
                        <label key={o.idopreme} className="flex flex-row items-center gap-2 my-2 font-semibold">
                            {o.nazivOpreme}: {o.cijenaNajma} €
                            <input
                                type="number"
                                min={0}
                                max={255}
                                value={quantities[o.idopreme] ?? 0}
                                onChange={(e) =>
                                    setQuantities(q => ({ ...q, [o.idopreme]: Number(e.target.value) }))
                                }
                                className="text-input"
                            />
                        </label>
                    ))}
                </Accordion>

                <Accordion header={"Usluge"}>
                    {usluge?.map(u => (
                        <label key={u.idusluge} className="flex flex-row items-center gap-2 my-2 font-semibold">
                            <input
                                type="checkbox"
                                checked={mojeUsluge.includes(u.idusluge)}
                                onChange={() => toggleUsluga(u.idusluge)}
                            />
                            {u.nazivusluge}: {u.cijenausluge} €
                        </label>
                    ))}
                </Accordion>

                <div className="min-h-12 text-navy">
                    {from && (
                        <>
                            <p>
                                {format(from, "dd.MM.yyyy.")} - {format(to, "dd.MM.yyyy.")}
                            </p>
                            {priceError ? (
                                <p className="font-semibold text-red-600">{priceError}</p>
                            ) : (
                                <p className="font-semibold">
                                    Broj dana: {days}, ukupno: {totalPrice == null ? "..." : Number(totalPrice).toFixed(2)}€
                                    {priceIsEstimate && " (procjena)"}
                                </p>
                            )}

                        </>
                    )}
                </div>

                <div className="flex flex-row justify-evenly mt-2 pt-2 border-t">
                    <button
                        type="button"
                        className="button fill-primary disabled:opacity-50"
                        disabled={!from || !validPeople}
                        onClick={() => onConfirm({ from, to, people, quantities, mojeUsluge})}
                    >
                        {isEdit ? "Spremi promjene" : "Potvrdi"}
                    </button>
                    <button type="button" className="button" onClick={onClose}>
                        Odustani
                    </button>
                </div>
            </div>
        </div>
    );
}

export default ReservationModal;