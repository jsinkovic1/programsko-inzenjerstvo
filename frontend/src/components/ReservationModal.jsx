import { useEffect, useState } from "react";
import { DayPicker } from "react-day-picker";
import { format, differenceInCalendarDays } from "date-fns";
import { hr } from "date-fns/locale";
import "react-day-picker/style.css";
import Accordion from "./Accordion";

function ReservationModal({ pricePerDay, bookedRanges = [], onClose, onConfirm, capacity, oprema, usluge }) {
    const [range, setRange] = useState(undefined);
    const [peopleInput, setPeopleInput] = useState("1");
    const people = Number(peopleInput);
    const validPeople = Number.isInteger(people) && people >= 1 && people <= capacity;

    const [quantities, setQuantities] = useState({}); // { [idopreme]: number }
    const [mojeUsluge, setMojeUsluge] = useState([]);
    const toggleUsluga = (id) =>
        setMojeUsluge(current =>
            current.includes(id) ? current.filter(x => x !== id) : [...current, id]
    );
    //Zatvori s ESC 
    useEffect(() => {
        const handleKey = (e) => e.key === "Escape" && onClose();
        window.addEventListener("keydown", handleKey);
        return () => window.removeEventListener("keydown", handleKey);
    }, [onClose]);
    const from = range?.from;
    const to = range?.to ?? from;
    const days = from ? differenceInCalendarDays(to, from) + 1 : 0;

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
                <h2 className="text-xl font-title font-bold text-navy mb-3">Odaberite datum</h2>

                <DayPicker
                    mode="range"
                    selected={range}
                    onSelect={setRange}
                    numberOfMonths={2}
                    disabled={[{ before: new Date() }, ...bookedRanges]}
                    excludeDisabled
                    locale={hr}
                />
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
                            <p className="font-semibold">
                                Broj dana: {days}, ukupno: {days * pricePerDay}€
                            </p>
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
                        Potvrdi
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