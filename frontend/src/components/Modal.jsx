import {Component} from "react";

class Modal extends Component {
    state = {
        closed: false,
    }

    handleSubmit = async (e) => {
        e.preventDefault()
        if (this.props.onSubmit)
        {
            const form = e.target;
            const data = new FormData(form);
            await this.props.onSubmit(data)
        }
            
        
        window.location.reload()
    }
    
    render () {
        if (this.state.closed)
            return null
            
        
        return (
        <div className={"absolute top-0 left-0 bottom-0 right-0 w-full h-full z-10000 " + (this.state.closed ? "invisible" : "")}>
            <div className={"absolute bg-black opacity-50 w-full h-full"}>

            </div>
            <div className={"absolute top-1/2 left-1/2  gap-2 transform -translate-x-1/2 -translate-y-1/2 flex flex-col items-center justify-center w-fit h-fit island"}>
                <div className={"font-title text-gray-800 text-lg"}>{this.props.title}</div>
                <form className={"flex flex-col gap-2"} onSubmit={this.handleSubmit}>
                    {this.props.content}
                    <div className={"flex flex-row gap-2 justify-stretch"}>
                        <button className={"button fill-primary grow"} type={"submit"}>Podnesi</button>
                        <button className={"button grow"} type={"button"} onClick={() => {window.location.reload()}}>Poništi</button>
                    </div>
                </form>
            </div>

        </div>
    )}
}

export default Modal