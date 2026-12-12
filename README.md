<p align="center"><img src="docs/images/banner.png" alt="PilotLookUp" width="720"></p>

# PilotLookUp
Инструмент для разработчиков и администраторов, позволяющий легко просматривать и изучать объекты Pilot.

# Установка

***Для одного пользователя:*** Разархивируйте PilotLookUp.zip по пути C:\Users\\{ВАШ ПОЛЬЗОВАТЕЛЬ}\AppData\Local\ASCON\\{ВАША ВЕРСИЯ PILOT}\Development.

***Для загрузки на сервер:*** "СЕРВИС>Модули расширения>Создать...>Расширение" в появившемся окне выберите PilotLookUp.zip и нажмите открыть.

# Обновление

PilotLookUp сам проверяет [релизы на GitHub](https://github.com/PilotOpenTools/PilotLookUp/releases) и предлагает установить новую версию: пункт меню PilotLookUp «Обновления…» (также кнопка в настройках). Если модуль загружен на сервер Pilot, обновить его может администратор или пользователь с правом на изменение объекта модуля; перед загрузкой проверяется, не обновили ли его в базе уже до вас. Подробности, отключение и подводные камни: [docs/updating.md](docs/updating.md).

# Скриншоты
![image](https://github.com/user-attachments/assets/edc6cb01-b136-401b-9733-db179652a8d6)

![image](https://github.com/user-attachments/assets/1af33970-7122-4159-8e98-638341369300)

![image](https://github.com/user-attachments/assets/49a2ca46-5f70-4c40-b437-f4ad3c601391)

<img width="1920" height="1023" alt="image" src="https://github.com/user-attachments/assets/fc6281f6-3338-4bd3-97fc-6763133d6a89" />


# Лицензия

Проект распространяется по лицензии [Apache 2.0](LICENSE).

# Участие

Перед отправкой issue или pull request ознакомьтесь с [руководством по участию](https://github.com/PilotOpenTools/.github/blob/main/CONTRIBUTING.md) и [Кодексом поведения](https://github.com/PilotOpenTools/.github/blob/main/CODE_OF_CONDUCT.md).

Сборка и отладка: [docs/development.md](docs/development.md). Выпуск релиза: [docs/releasing.md](docs/releasing.md). Обновление из релизов: [docs/updating.md](docs/updating.md).


### Сервер и права пользователя

Имя сервера указано в заголовке PilotLookUp в верхнем меню PilotOpenTools (все расширения PilotOpenTools собраны в этой одной выпадающей кнопке).

В режиме просмотра объекта выберите объект слева и нажмите значок пользователя со щитом в левой панели («Права пользователя на объект»). Откроется окно PilotLookUp. Введите часть ФИО или логина и выберите сотрудника из списка. Pilot рассчитает его действующие права на выбранный объект с учётом наследования и групп. Команда также доступна из контекстного меню объекта.

Под итоговыми правами видны действующие разрешения и запреты для должностей, подразделений и групп пользователя. У каждой записи указано, назначена ли она на выбранном объекте или откуда унаследована. У администратора базы окно показывает его роль как основание доступа.
