using Ascon.Pilot.SDK;
using PilotLookUp.Core;
using System;
using System.Threading;
using System.Threading.Tasks;
using IDataObject = Ascon.Pilot.SDK.IDataObject;

namespace PilotLookUp.Core
{
    public class ObjectLoader : IObserver<IDataObject>
    {
        private readonly IObjectsRepository _repository;
        private IDisposable _subscription;
        private TaskCompletionSource<IDataObject> _tcs;
        private long _changesetId;

        public ObjectLoader(IObjectsRepository repository)
        {
            _repository = repository;
        }

        public Task<IDataObject> Load(Guid id, long changesetId = 0)
        {
            _changesetId = changesetId;
            _tcs = new TaskCompletionSource<IDataObject>();
            _subscription = _repository.SubscribeObjects(new[] { id }).Subscribe(this);
            // Some repositories deliver a cached value synchronously from Subscribe.
            if (_tcs.Task.IsCompleted)
                DisposeSubscription();

            return _tcs.Task;
        }

        public async Task<IDataObject> LoadWithTimeout(Guid guid, int timeoutMilliseconds = PilotTimeouts.ObjectLoadMs)
        {
            var loadTask = Load(guid);
            var delayTask = Task.Delay(timeoutMilliseconds);

            // Ожидаем завершения одной из задач - загрузки данных или таймаута
            var completedTask = await Task.WhenAny(loadTask, delayTask);

            if (completedTask == loadTask)
            {
                // Если загрузка завершилась, возвращаем результат
                return await loadTask;
            }

            // Таймаут: снимаем подписку, иначе она живет до конца сессии
            DisposeSubscription();
            _tcs.TrySetResult(null);
            return null;
        }

        public void OnNext(IDataObject value)
        {
            // Не объект (или нет доступа): Pilot отвечает NoData -> NonExistent за миллисекунды
            if (value.State == DataState.NonExistent)
            {
                _tcs.TrySetResult(null);
                DisposeSubscription();
                return;
            }

            if (value.State != DataState.Loaded)
                return;

            if (_changesetId != 0 && value.LastChange() < _changesetId)
                return;

            _tcs.TrySetResult(value);
            DisposeSubscription();
        }

        public void OnError(Exception error) 
        {
            _tcs?.TrySetException(error);
            DisposeSubscription();
        }

        public void OnCompleted() { }

        private void DisposeSubscription() => Interlocked.Exchange(ref _subscription, null)?.Dispose();
    }
}
