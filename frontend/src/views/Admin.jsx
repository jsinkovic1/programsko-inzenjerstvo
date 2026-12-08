import Header from "../components/Header.jsx";
import "../App.css"
import Footer from "../components/Footer.jsx";
import {useEffect, useState} from "react";
import Vessel from "../models/Vessel.js";
import {FaWrench} from "react-icons/fa6";
import Harbor from "../models/Harbor.js";

function VesselElement(vessel)
{
    return (
        <div className={"flex flex-row items-center h-10"}>
            <span className={"align-middle text-lg"}>
                {vessel.name}
            </span>
            <button className={"icon-button fill-accent w-10 ml-2"}>
                <FaWrench id={"icon"} />
            </button>
        </div>
    )
}

function HarborElement(harbor)
{
    return (
        <div className={"flex flex-row items-center h-10"}>
            <span className={"align-middle text-lg"}>
                {harbor.name}
            </span>
            <button className={"icon-button fill-accent w-10 ml-2"}>
                <FaWrench id={"icon"} />
            </button>
        </div>
    )
}

export default function Admin() {
    const [vessels, setVessels] = useState(null)
    const [harbors, setHarbors] = useState(null)
    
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
                        {vessels?.map(x => VesselElement(x))}
                    </div>
                </div>
                <div className={"island w-full flex flex-col"}>
                    <div className={"text-lg font-title text-gray-800"}>
                        Luke
                    </div>
                    <div className={"bg-gray-100 h-full p-2 rounded-md flex flex-col gap-2"}>
                        {harbors?.map(x => HarborElement(x))}
                    </div>
                </div>
                <div className={"island w-full"}></div>
            </div>
            <Footer/>
        </div>
    );
}