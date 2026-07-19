module HoverTrans.Tests.DomainTests

open Xunit
open FsUnit
open Domain

[<Fact>]
let ``Domain: TargetUnit enum validation`` () =
    let sentence = TargetUnit.Sentence
    let paragraph = TargetUnit.Paragraph
    sentence |> should not' (equal paragraph)
