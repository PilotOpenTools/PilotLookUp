<p align="center"><img src="docs/images/banner.png" alt="PilotLookUp" width="720"></p>

# PilotLookUp
Инструмент для разработчиков и администраторов, позволяющий легко просматривать и изучать объекты Pilot.

# Установка

***Для одного пользователя:*** Разархивируйте PilotLookUp.zip по пути C:\Users\\{ВАШ ПОЛЬЗОВАТЕЛЬ}\AppData\Local\ASCON\\{ВАША ВЕРСИЯ PILOT}\Development.

***Для загрузки на сервер:*** "СЕРВИС>Модули расширения>Создать...>Расширение" в появившемся окне выберите PilotLookUp.zip и нажмите открыть.

# Скриншоты
![image](https://github.com/user-attachments/assets/edc6cb01-b136-401b-9733-db179652a8d6)

![image](https://github.com/user-attachments/assets/1af33970-7122-4159-8e98-638341369300)

![image](https://github.com/user-attachments/assets/49a2ca46-5f70-4c40-b437-f4ad3c601391)

<img width="1920" height="1023" alt="image" src="https://github.com/user-attachments/assets/fc6281f6-3338-4bd3-97fc-6763133d6a89" />


# Лицензия

Проект распространяется по лицензии [Apache 2.0](LICENSE).

# Участие

Перед отправкой issue или pull request ознакомьтесь с [руководством по участию](https://github.com/PilotOpenTools/.github/blob/main/CONTRIBUTING.md) и [Кодексом поведения](https://github.com/PilotOpenTools/.github/blob/main/CODE_OF_CONDUCT.md).

Сборка и отладка: [docs/development.md](docs/development.md). Выпуск релиза: [docs/releasing.md](docs/releasing.md).


### База и права пользователя

В заголовке меню PilotLookUp отображается имя базы из адреса подключения, если клиент предоставляет `IClientInfo` и адрес содержит имя базы. Если данные недоступны, остаётся заголовок PilotLookUp.

В контекстном меню одного выделенного объекта выберите «Права пользователя на объект». Команда открывает штатное окно «Настройки совместного доступа» Pilot, где можно выбрать субъект оргструктуры и просмотреть его эффективные права. Это штатное окно также позволяет изменять права при наличии соответствующих полномочий. Доступность выбора пользователя и состав отображаемых сведений зависят от версии клиента Pilot.
