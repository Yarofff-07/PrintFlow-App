using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace PrintFlow.Infrastructure;

public static class UkrainianModelBindingMessages
{
    public static void UseUkrainian(this DefaultModelBindingMessageProvider messages)
    {
        messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"Неправильне значення «{value}» у полі «{field}».");
        messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"Неправильне значення «{value}».");
        messages.SetValueIsInvalidAccessor(value => $"Неправильне значення «{value}».");
        messages.SetUnknownValueIsInvalidAccessor(field => $"Неправильне значення в полі «{field}».");
        messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Неправильне значення.");
        messages.SetValueMustBeANumberAccessor(field => $"Поле «{field}» має бути числом.");
        messages.SetNonPropertyValueMustBeANumberAccessor(() => "Значення має бути числом.");
        messages.SetValueMustNotBeNullAccessor(_ => "Заповніть це поле.");
        messages.SetMissingBindRequiredValueAccessor(field => $"Заповніть поле «{field}».");
        messages.SetMissingKeyOrValueAccessor(() => "Заповніть це поле.");
        messages.SetMissingRequestBodyRequiredValueAccessor(() => "Запит порожній.");
    }
}
