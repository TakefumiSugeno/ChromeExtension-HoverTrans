module Translation

open Domain
open Fable.Core
open Fable.Core.JsInterop
open Browser.Dom

let tryTranslateWithBuiltIn (text: string) (abortController: obj) : Async<string option> =
    async {
        try
            let ai = window?ai
            let translation = window?translation
            
            // Check for modern Chrome 131+ ai.translator API
            if not (isNull ai) && not (isNull ai?translator) then
                let canTranslatePromise : JS.Promise<string> = 
                    ai?translator?canTranslate(createObj [ "sourceLanguage" ==> "en"; "targetLanguage" ==> "ja" ])
                let! canTranslate = Async.AwaitPromise canTranslatePromise
                if canTranslate.ToString() <> "no" then
                    let signal = if isNull abortController then null else abortController?signal
                    let options = createObj [ 
                        "sourceLanguage" ==> "en"
                        "targetLanguage" ==> "ja"
                        "signal" ==> signal
                    ]
                    let createPromise : JS.Promise<obj> = ai?translator?create(options)
                    let! translator = Async.AwaitPromise createPromise
                    let translatePromise : JS.Promise<string> = translator?translate(text)
                    let! translated = Async.AwaitPromise translatePromise
                    return Some translated
                else
                    return None
            // Check for alternative/older translation API
            elif not (isNull translation) then
                let canTranslatePromise : JS.Promise<string> = 
                    translation?canTranslate(createObj [ "sourceLanguage" ==> "en"; "targetLanguage" ==> "ja" ])
                let! canTranslate = Async.AwaitPromise canTranslatePromise
                if canTranslate.ToString() <> "no" then
                    let signal = if isNull abortController then null else abortController?signal
                    let options = createObj [ 
                        "sourceLanguage" ==> "en"
                        "targetLanguage" ==> "ja"
                        "signal" ==> signal
                    ]
                    let createPromise : JS.Promise<obj> = translation?create(options)
                    let! translator = Async.AwaitPromise createPromise
                    let translatePromise : JS.Promise<string> = translator?translate(text)
                    let! translated = Async.AwaitPromise translatePromise
                    return Some translated
                else
                    return None
            else
                return None
        with
        | _ -> return None
    }

let fetchMyMemory (text: string) (config: ExtensionConfig) (abortController: obj) : Async<Result<string, TranslationError>> =
    async {
        try
            let encodedText = window.encodeURIComponent(text)
            let emailParam = 
                if not (System.String.IsNullOrEmpty(config.MyMemoryEmail)) then
                    sprintf "&de=%s" (window.encodeURIComponent(config.MyMemoryEmail))
                else ""
            let url = sprintf "https://api.mymemory.translated.net/get?q=%s&langpair=en|ja%s" encodedText emailParam
            
            let signal = 
                if isNull abortController then null
                else abortController?signal

            let init = createObj [ "signal" ==> signal ]

            let fetchPromise : JS.Promise<obj> = window?fetch(url, init)
            let! response = Async.AwaitPromise fetchPromise
            
            let ok: bool = unbox response?ok
            if not ok then
                let status: int = unbox response?status
                return Result.Error (NetworkError (sprintf "HTTP error: %d" status))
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
                        else sprintf "API error status: %d" (int responseStatus.Value)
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

let fetchTranslation (text: string) (config: ExtensionConfig) (abortController: obj) : Async<Result<string, TranslationError>> =
    async {
        match config.PreferredApi with
        | TranslationApi.BuiltInAi ->
            let! builtInResult = tryTranslateWithBuiltIn text abortController
            match builtInResult with
            | Some translated ->
                if translated.Trim().ToLower() = text.Trim().ToLower() then
                    return Result.Error SameLanguage
                else
                    return Result.Ok translated
            | None ->
                return! fetchMyMemory text config abortController
        | TranslationApi.MyMemory ->
            return! fetchMyMemory text config abortController
    }
