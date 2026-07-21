module HoverTrans.Tests.TranslationTests

open Xunit
open FsUnit
open Domain

[<Fact>]
let ``Translation: fetchTranslation test placeholder`` () =
    let result = true
    result |> should be True
