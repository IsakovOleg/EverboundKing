using UnityEngine;

public static class FantasyNameLibrary
{
    private static readonly string[] maleNames =
    {
        "Ардор",
        "Белтар",
        "Вальнер",
        "Греник",
        "Дарвек",
        "Ельмар",
        "Жарек",
        "Зорвин",
        "Ильсар",
        "Кайдор",
        "Лоркан",
        "Мирвен",
        "Нордик",
        "Орваль",
        "Первин",
        "Раверн",
        "Сайлор",
        "Торвик",
        "Ульмар",
        "Фарден",
        "Хальрик",
        "Церван",
        "Чарвин",
        "Шеймар",
        "Элвик",
        "Юрвен",
        "Ярмир",
        "Борвей",
        "Келдор",
        "Тарвин"
    };

    private static readonly string[] femaleNames =
    {
        "Аэлина",
        "Белмира",
        "Вирена",
        "Глория",
        "Дарина",
        "Эльвира",
        "Жасмира",
        "Зорина",
        "Ильмира",
        "Кайра",
        "Лиорена",
        "Мирель",
        "Норина",
        "Орлена",
        "Присса",
        "Равена",
        "Сайрина",
        "Талмира",
        "Ульвия",
        "Фарина",
        "Хелмира",
        "Церина",
        "Чарина",
        "Шайлена",
        "Элория",
        "Ювена",
        "Ясмира",
        "Беренис",
        "Келира",
        "Тарина"
    };

    public static string GetRandomName(CharacterGender gender)
    {
        string[] pool = gender == CharacterGender.Female ? femaleNames : maleNames;

        if (pool == null || pool.Length == 0)
            return "Безымянный";

        return pool[Random.Range(0, pool.Length)];
    }
}