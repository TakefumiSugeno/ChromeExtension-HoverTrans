module Options

open Domain
open Fable.Core
open Fable.Core.JsInterop
open Browser.Dom

let defaultValue = {
    HoverDelayMs = 500
    Unit = TargetUnit.Sentence
    PreferredApi = TranslationApi.BuiltInAi
    MyMemoryEmail = ""
}

let loadConfig (callback: ExtensionConfig -> unit) : unit =
    let chrome = window?chrome
    if isNull chrome || isNull chrome?storage || isNull chrome?storage?sync then
        callback defaultValue
    else
        let keys = createObj [
            "hoverDelayMs" ==> defaultValue.HoverDelayMs
            "targetUnit" ==> "Sentence"
            "preferredApi" ==> "BuiltInAi"
            "myMemoryEmail" ==> ""
        ]
        
        chrome?storage?sync?get(keys, fun (res: obj) ->
            let hoverDelayMs = unbox res?hoverDelayMs
            let unitStr: string = unbox res?targetUnit
            let unit = 
                if unitStr = "Paragraph" then TargetUnit.Paragraph
                else TargetUnit.Sentence
            let preferredApiStr: string = unbox res?preferredApi
            let preferredApi = 
                if preferredApiStr = "MyMemory" then TranslationApi.MyMemory
                else TranslationApi.BuiltInAi
            let myMemoryEmail: string = unbox res?myMemoryEmail
                
            callback { 
                HoverDelayMs = hoverDelayMs 
                Unit = unit 
                PreferredApi = preferredApi
                MyMemoryEmail = if isNull myMemoryEmail then "" else myMemoryEmail
            }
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
        let apiStr = 
            match config.PreferredApi with
            | TranslationApi.MyMemory -> "MyMemory"
            | TranslationApi.BuiltInAi -> "BuiltInAi"
            
        let data = createObj [
            "hoverDelayMs" ==> config.HoverDelayMs
            "targetUnit" ==> unitStr
            "preferredApi" ==> apiStr
            "myMemoryEmail" ==> config.MyMemoryEmail
        ]
        
        chrome?storage?sync?set(data, onComplete)

let init () =
    let delayInput = document.getElementById("hover-delay") :?> Browser.Types.HTMLInputElement
    let unitSelect = document.getElementById("target-unit") :?> Browser.Types.HTMLSelectElement
    let apiSelect = document.getElementById("preferred-api") :?> Browser.Types.HTMLSelectElement
    let emailInput = document.getElementById("mymemory-email") :?> Browser.Types.HTMLInputElement
    let emailGroup = document.getElementById("mymemory-email-group")
    let saveButton = document.getElementById("save-button") :?> Browser.Types.HTMLButtonElement

    let updateEmailVisibility () =
        if not (isNull apiSelect || isNull emailGroup) then
            if apiSelect.value = "MyMemory" then
                emailGroup?style?display <- "block"
            else
                emailGroup?style?display <- "none"

    if not (isNull apiSelect) then
        apiSelect.addEventListener("change", fun _ -> updateEmailVisibility())

    if not (isNull delayInput || isNull unitSelect || isNull apiSelect || isNull emailInput || isNull saveButton) then
        loadConfig (fun config ->
            delayInput.value <- string config.HoverDelayMs
            unitSelect.value <- 
                match config.Unit with
                | TargetUnit.Paragraph -> "Paragraph"
                | TargetUnit.Sentence -> "Sentence"
            apiSelect.value <-
                match config.PreferredApi with
                | TranslationApi.MyMemory -> "MyMemory"
                | TranslationApi.BuiltInAi -> "BuiltInAi"
            emailInput.value <- config.MyMemoryEmail
            updateEmailVisibility()
        )
        
        saveButton.addEventListener("click", fun _ ->
            let delayVal = 
                match System.Int32.TryParse(delayInput.value) with
                | true, v -> v
                | false, _ -> defaultValue.HoverDelayMs
                
            let unitVal = 
                if unitSelect.value = "Paragraph" then TargetUnit.Paragraph
                else TargetUnit.Sentence
                
            let apiVal =
                if apiSelect.value = "MyMemory" then TranslationApi.MyMemory
                else TranslationApi.BuiltInAi
                
            let emailVal = emailInput.value
                
            let newConfig = { 
                HoverDelayMs = delayVal 
                Unit = unitVal 
                PreferredApi = apiVal
                MyMemoryEmail = emailVal
            }
            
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
