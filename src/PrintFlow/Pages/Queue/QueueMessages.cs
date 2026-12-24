using PrintFlow.Services.Queue;

namespace PrintFlow.Pages.Queue;

public static class QueueMessages
{
    public static string Describe(QueueResult result) => result switch
    {
        QueueResult.OrderNotActive => "Завдання можна додавати лише до запланованих замовлень або тих, що виконуються.",
        QueueResult.TooMany => "Кількість більша, ніж залишилося запланувати.",
        QueueResult.InvalidPrinter => "Виберіть активний принтер зі списку.",
        QueueResult.DoesNotFit => "Модель не вміщується в камеру цього принтера.",
        QueueResult.InvalidSpool => "Виберіть котушку цього матеріалу, яка не в архіві.",
        QueueResult.WrongState => "Завдання вже в іншому стані. Оновіть сторінку.",
        QueueResult.PrinterBusy => "Принтер уже друкує інше завдання.",
        QueueResult.PrinterUnavailable => "Принтер недоступний: перевірте його стан.",
        QueueResult.NoSpool => "Спочатку виберіть котушку: відкрийте завдання кнопкою «Змінити».",
        QueueResult.InsufficientStock => "На котушці менше матеріалу, ніж указано. Виправте залишок котушки на складі або вкажіть іншу вагу.",
        _ => "Завдання щойно змінилося. Перевірте його й спробуйте ще раз.",
    };
}
