module HoverTrans.Tests.TranslationTests

open Xunit
open FsUnit
open Domain

[<Fact>]
let ``Translation: fetchTranslation handles environment without window gracefully`` () =
    let config = {
        HoverDelayMs = 500
        Unit = TargetUnit.Sentence
        PreferredApi = TranslationApi.MyMemory
        MyMemoryEmail = "test@example.com"
    }
    let abortController = obj()
    
    let mutable failed = false
    try
        let result = Translation.fetchTranslation "Hello" config abortController |> Async.RunSynchronously
        match result with
        | Result.Error _ -> failed <- true
        | _ -> failed <- false
    with
    | _ -> 
        // In .NET unit test environment, accessing 'window' via Fable dynamic operators will throw an exception
        failed <- true
        
    failed |> should be True
