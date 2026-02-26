-- ============================================================
-- Обновление путей к изображениям
-- Реальные файлы хранятся в папке image/ (корень проекта)
-- ============================================================

-- 1. ЛОГОТИПЫ КЛУБОВ
UPDATE clubs SET logo_path = 'logo_oskol_loko_🚂.png'       WHERE id = 1;
UPDATE clubs SET logo_path = 'Dinamo_Voronezh.png'           WHERE id = 2;
UPDATE clubs SET logo_path = 'Spartak_Tambov.png'            WHERE id = 3;
UPDATE clubs SET logo_path = 'Torpedo_Kursk.png'             WHERE id = 4;
UPDATE clubs SET logo_path = 'Metall_Lipetsk.png'            WHERE id = 5;
UPDATE clubs SET logo_path = 'Energy_Belgorod.png'           WHERE id = 6;
UPDATE clubs SET logo_path = 'Sokol_Saratov.png'             WHERE id = 7;

-- 2. ФОТО ИГРОКОВ (persons id 1–25)
-- Игроки
UPDATE persons SET photo_path = 'S600xU_2x.webp' WHERE id = 1; -- Батраков
UPDATE persons SET photo_path = 'Самаров_Александр.png'          WHERE id = 2;
UPDATE persons SET photo_path = 'Мелёхин_Майкл.png'              WHERE id = 3;
UPDATE persons SET photo_path = 'Мишель_Хесус.png'               WHERE id = 4;
UPDATE persons SET photo_path = 'Джо_Лавамер.png'                WHERE id = 5;
UPDATE persons SET photo_path = 'Лаутерали_Франческо.png'        WHERE id = 6;
UPDATE persons SET photo_path = 'Юсуф-Изи_Монограмле.png'        WHERE id = 7;
UPDATE persons SET photo_path = 'Политсаевич_Якоб.png'           WHERE id = 8;
UPDATE persons SET photo_path = 'Данил_Квантум.png'              WHERE id = 9;
UPDATE persons SET photo_path = 'Карпин_Данил.png'               WHERE id = 10;
UPDATE persons SET photo_path = 'Дмитрий_Балалай.png'            WHERE id = 11;
UPDATE persons SET photo_path = 'Мемель-Косицин_Василий.png'     WHERE id = 12;
UPDATE persons SET photo_path = 'Кремия-Рус_Хосе.png'            WHERE id = 13;
UPDATE persons SET photo_path = 'Роберто_Дурто.png'              WHERE id = 14;
UPDATE persons SET photo_path = 'Серд_Крул-Лурк.png'             WHERE id = 15;
UPDATE persons SET photo_path = 'Альберт_Парунашвили.png'        WHERE id = 16;
UPDATE persons SET photo_path = 'Правандовский_Троберт.png'      WHERE id = 17;
UPDATE persons SET photo_path = 'Юрий_Маштаков.png'              WHERE id = 18;
UPDATE persons SET photo_path = 'Работник_Бартоломей.png'        WHERE id = 19;
UPDATE persons SET photo_path = 'Следователь_Анатолий.png'       WHERE id = 20;
UPDATE persons SET photo_path = 'Волков_Иван.png'                WHERE id = 21;
UPDATE persons SET photo_path = 'Сергеев_Никита.png'             WHERE id = 22;
UPDATE persons SET photo_path = 'Омар_Диалло.png'                WHERE id = 23;
UPDATE persons SET photo_path = 'Козлов_Артём.png'               WHERE id = 24;
UPDATE persons SET photo_path = 'Хорват_Матео.png'               WHERE id = 25;

-- 3. ФОТО ТРЕНЕРОВ (persons id 26–37)
-- Файлы: Semenov.png, Алексей Петрович Иванов.png, Виктор Михайлович Зайцев.png,
--         Владимир Олегович Кузнецов.png, Дмитрий Александрович Орлов.png,
--         Игорь Петрович Николаев.png (но тренер Петров, а не Николаев),
--         Максим Игоревич Новиков.png, Николай Андреевич Фёдоров.png,
--         Олег Викторович Морозов.png, Павел Дмитриевич Соколов.png,
--         Роман Сергеевич Лебедев.png, Сергей Павлович Никитин.png

UPDATE persons SET photo_path = 'Semenov.png'                             WHERE id = 26;  -- Семёнов
UPDATE persons SET photo_path = 'Игорь Петрович Николаев.png'             WHERE id = 27;  -- Петров (используем доступное фото)
UPDATE persons SET photo_path = 'Сергей Павлович Никитин.png'             WHERE id = 28;  -- Никитин
UPDATE persons SET photo_path = 'Дмитрий Александрович Орлов.png'         WHERE id = 29;  -- Орлов
UPDATE persons SET photo_path = 'Виктор Михайлович Зайцев.png'            WHERE id = 30;  -- Зайцев
UPDATE persons SET photo_path = 'Олег Викторович Морозов.png'             WHERE id = 31;  -- Морозов
UPDATE persons SET photo_path = 'Алексей Петрович Иванов.png'             WHERE id = 32;  -- Иванов
UPDATE persons SET photo_path = 'Николай Андреевич Фёдоров.png'           WHERE id = 33;  -- Фёдоров
UPDATE persons SET photo_path = 'Владимир Олегович Кузнецов.png'          WHERE id = 34;  -- Кузнецов
UPDATE persons SET photo_path = 'Павел Дмитриевич Соколов.png'            WHERE id = 35;  -- Соколов
UPDATE persons SET photo_path = 'Роман Сергеевич Лебедев.png'             WHERE id = 36;  -- Лебедев
UPDATE persons SET photo_path = 'Максим Игоревич Новиков.png'             WHERE id = 37;  -- Новиков

-- 4. Обновить названия турниров согласно документу
UPDATE tournaments SET name = 'Лига Черноземья'              WHERE id = 1;
UPDATE tournaments SET name = 'Кубок Имени Андрея Аршавина'  WHERE id = 2;
