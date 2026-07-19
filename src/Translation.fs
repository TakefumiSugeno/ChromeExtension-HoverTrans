module Translation

open Domain

let fetchTranslation (text: string) (abortController: obj) : Async<Result<string, TranslationError>> =
    async {
        return Result.Error (NetworkError "Not implemented")
    }
