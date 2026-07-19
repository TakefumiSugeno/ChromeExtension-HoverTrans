module Translation

open Domain
open Fable.Core
open Fable.Core.JsInterop
open Browser.Dom

let fetchTranslation (text: string) (abortController: obj) : Async<Result<string, TranslationError>> =
    async {
        try
            let encodedText = window.encodeURIComponent(text)
            let url = sprintf "https://api.mymemory.translated.net/get?q=%s&langpair=en|ja" encodedText
            
            let signal = 
                if isNull abortController then null
                else abortController?signal

            let init = createObj [ "signal" ==> signal ]

            let fetchPromise : JS.Promise<obj> = window?fetch(url, init)
            let! response = Async.AwaitPromise fetchPromise
            
            let ok: bool = unbox response?ok
            if not ok then
                let status: float = unbox response?status
                return Result.Error (NetworkError (sprintf "HTTP error: %f" status))
            else
                let jsonPromise : JS.Promise<obj> = response?json()
                let! data = Async.AwaitPromise jsonPromise
                
                let responseStatus = 
                    if not (isNull data?responseStatus) then
                        let s = data?responseStatus.ToString()
                        match System.Double.TryParse(s) with
                        | true, v -> Some v
                        | _ -> None
                    else None

                let translatedText: string = unbox data?responseData?translatedText
                let responseDetails: string = 
                    if isNull data?responseDetails then ""
                    else unbox data?responseDetails

                if responseStatus.IsSome && responseStatus.Value <> 200.0 then
                    let errMsg = 
                        if not (System.String.IsNullOrEmpty(responseDetails)) then responseDetails
                        elif not (System.String.IsNullOrEmpty(translatedText)) then translatedText
                        else sprintf "API error status: %f" responseStatus.Value
                    return Result.Error (NetworkError errMsg)
                elif not (isNull translatedText) && (translatedText.Contains("QUERY LIMIT EXCEEDED") || translatedText.Contains("MYMEMORY WARNING")) then
                    return Result.Error (NetworkError translatedText)
                elif System.String.IsNullOrEmpty(translatedText) then
                    return Result.Error (NetworkError "Empty response from API")
                elif translatedText.Trim().ToLower() = text.Trim().ToLower() then
                    return Result.Error SameLanguage
                else
                    return Result.Ok translatedText
        with
        | ex ->
            return Result.Error (NetworkError ex.Message)
    }
