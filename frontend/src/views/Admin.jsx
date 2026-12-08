import Header from "../components/Header.jsx";
import "../App.css"
import Footer from "../components/Footer.jsx";
import {useEffect, useState} from "react";
import Vessel from "../models/Vessel.js";
import {FaMinus, FaPlus, FaWrench} from "react-icons/fa6";
import Harbor from "../models/Harbor.js";
import Modal from "../components/Modal.jsx";

function VesselElement(vessel, setModalCallback)
{
    return (
        <div className={"flex flex-row justify-end items-center h-10"}>
            <span className={"align-middle grow text-lg"}>
                {vessel.name}
            </span>
            <button onClick={() => { setModalCallback(VesselModal(vessel)) }} className={"icon-button fill-accent w-10 ml-2"}>
                <FaWrench id={"icon"} />
            </button>
            <button className={"icon-button w-10 ml-2"}>
                <FaMinus id={"icon"} />
            </button>
        </div>
    )
}

function VesselModal(vessel)
{
    return <Modal title={"Dodaj novo plovilo"} content={(
        <>
            <input type="text" required className={"text-input"} placeholder={"Naziv plovila"} defaultValue={vessel?.name} />
            <input type="number" required className={"text-input"} placeholder={"Godina proizvodnje"} defaultValue={vessel?.yearofproduction } />
            <input type="number" required className={"text-input"} placeholder={"Kapacitet"} defaultValue={vessel?.capacity} />
            <input type="number" required className={"text-input"} placeholder={"Broj soba"} defaultValue={vessel?.rooms} />
            <input type="number" required className={"text-input"} placeholder={"Broj lezajeva"} defaultValue={vessel?.beds} />
            <input type="text" required className={"text-input"} placeholder={"Model"} defaultValue={vessel?.model} />
            <input type="number" required className={"text-input"} placeholder={"Dnevna cijena najma"} defaultValue={vessel?.dailycost} />
        </>
    )} />
}

function HarborElement(harbor, setModalCallback)
{
    return (
        <div className={"flex flex-row justify-end items-center h-10"}>
            <span className={"align-middle text-lg grow"}>
                {harbor.name}
            </span>
            <button onClick={() => { setModalCallback(HarborModal(harbor)) }} className={"icon-button fill-accent w-10 ml-2"}>
                <FaWrench id={"icon"} />
            </button>
            <button className={"icon-button w-10 ml-2"}>
                <FaMinus id={"icon"} />
            </button>
        </div>
    )
}

function HarborModal(harbor)
{
    return <Modal title={"Dodaj novu luku"} content={(
        <>
            <input type="text" required className={"text-input"} placeholder={"Naziv luke"} defaultValue={harbor?.name} />
            <input type="text" required className={"text-input"} placeholder={"Mjesto"} defaultValue={harbor?.place} />
            <input type="number" required step={"0.00001"} className={"text-input"} placeholder={"Latituda"} defaultValue={harbor?.lat} />
            <input type="number" required step={"0.00001"} className={"text-input"} placeholder={"Longituda"} defaultValue={harbor?.lng} />
        </>
    )} />
}

export default function Admin() {
    const [vessels, setVessels] = useState(null)
    const [harbors, setHarbors] = useState(null)
    const [activeModal, setActiveModal] = useState(null)
    
    useEffect(() => {
        Vessel.GetAll().then(data => setVessels(data))
    }, [])

    useEffect(() => {
        Harbor.GetAll().then(data => setHarbors(data))
    }, [])
    
    return (
        <div className={"min-h-dvh h-fit flex flex-col bg-gray-100"}>
            <Header/>
            <div className={"h-full w-full bg-gray-100 grow flex flex-row items-stretch justify-stretch"}>
                <div className={"island w-full flex flex-col"}>
                    <div className={"text-lg font-title text-gray-800"}>
                        Plovila
                    </div>
                    <div className={"bg-gray-100 h-full p-2 rounded-md flex flex-col gap-2"}>
                        {vessels?.map(x => VesselElement(x, setActiveModal))}
                        <button onClick={() => { setActiveModal(VesselModal()) }} className={"icon-button fill-primary w-10 ml-2"}>
                            <FaPlus id={"icon"} />
                        </button>
                    </div>
                </div>
                <div className={"island w-full flex flex-col"}>
                    <div className={"text-lg font-title text-gray-800"}>
                        Luke
                    </div>
                    <div className={"bg-gray-100 h-full p-2 rounded-md flex flex-col gap-2"}>
                        {harbors?.map(x => HarborElement(x, setActiveModal))}
                        <button onClick={() => { setActiveModal(HarborModal()) }} className={"icon-button fill-primary w-10 ml-2"}>
                            <FaPlus id={"icon"} />
                        </button>
                        
                    </div>
                </div>
                <div className={"island w-full"}></div>
            </div>
            {activeModal}
            <Footer/>
        </div>
    );
}