import Header from "../components/Header.jsx";
import "../App.css"
import Footer from "../components/Footer.jsx";

export default function Manage() {
    return (
        <div className={"min-h-screen flex flex-col bg-gray-100"}>
            <Header/>
            <Footer/>
        </div>
    );
}