module Options

open Domain
open Fable.Core
open Fable.Core.JsInterop
open Browser.Dom

let defaultValue = {
    HoverDelayMs = 500
    Unit = TargetUnit.Sentence
}

let loadConfig (callback: ExtensionConfig -> unit) : unit =
    let chrome = window?chrome
    if isNull chrome || isNull chrome?storage || isNull chrome?storage?sync then
        callback defaultValue
    else
        let keys = createObj [
            "hoverDelayMs" ==> defaultValue.HoverDelayMs
            "targetUnit" ==> "Sentence"
        ]
        
        chrome?storage?sync?get(keys, fun (res: obj) ->
            let hoverDelayMs = unbox res?hoverDelayMs
            let unitStr: string = unbox res?targetUnit
            let unit = 
                if unitStr = "Paragraph" then TargetUnit.Paragraph
                else TargetUnit.Sentence
                
            callback { HoverDelayMs = hoverDelayMs; Unit = unit }
        )

let saveConfig (config: ExtensionConfig) (onComplete: unit -> unit) : unit =
    let chrome = window?chrome
    if isNull chrome || isNull chrome?storage || isNull chrome?storage?sync then
        onComplete()
    else
        let unitStr = 
            match config.Unit with
            | TargetUnit.Paragraph -> "Paragraph"
            | TargetUnit.Sentence -> "Sentence"
            
        let data = createObj [
            "hoverDelayMs" ==> config.HoverDelayMs
            "targetUnit" ==> unitStr
        ]
        
        chrome?storage?sync?set(data, onComplete)

let init () =
    let delayInput = document.getElementById("hover-delay") :?> Browser.Types.HTMLInputElement
    let unitSelect = document.getElementById("target-unit") :?> Browser.Types.HTMLSelectElement
    let saveButton = document.getElementById("save-button") :?> Browser.Types.HTMLButtonElement

    if not (isNull delayInput || isNull unitSelect || isNull saveButton) then
        loadConfig (fun config ->
            delayInput.value <- string config.HoverDelayMs
            unitSelect.value <- 
                match config.Unit with
                | TargetUnit.Paragraph -> "Paragraph"
                | TargetUnit.Sentence -> "Sentence"
        )
        
        saveButton.addEventListener("click", fun _ ->
            let delayVal = 
                match System.Int32.TryParse(delayInput.value) with
                | true, v -> v
                | false, _ -> defaultValue.HoverDelayMs
                
            let unitVal = 
                if unitSelect.value = "Paragraph" then TargetUnit.Paragraph
                else TargetUnit.Sentence
                
            let newConfig = { HoverDelayMs = delayVal; Unit = unitVal }
            
            let originalText = saveButton.innerText
            saveButton.innerText <- "保存中..."
            saveButton.setAttribute("disabled", "true")
            
            saveConfig newConfig (fun () ->
                window.setTimeout((fun () ->
                    saveButton.innerText <- "保存完了!"
                    window.setTimeout((fun () ->
                        saveButton.innerText <- originalText
                        saveButton.removeAttribute("disabled")
                    ), 1000) |> ignore
                ), 300) |> ignore
            )
        )

#if FABLE_COMPILER
window.addEventListener("DOMContentLoaded", fun _ ->
    init()
)
#endif
