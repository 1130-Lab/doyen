using CrossExchange.Doyen.Models;
using System.Collections.Generic;

namespace CrossExchange.Doyen.Scripting.Algorithms
{
    internal interface IAlgorithmManagerInterface
    {

        public void Initialize(string serverAddress, string clientAddress, IEnumerable<Models.DoyenExchange> exchanges, List<string> ignoreList);

        public void InitializeAlgorithm(string algorithmName, string algorithmId, out DoyenAlgorithm newAlgorithm);

        public void StartAlgorithm(string algorithmId, string optionsJson);

        public void PauseAlgorithm(string algorithmId);

        public void ResumeAlgorithm(string algorithmId);

        public void StopAlgorithm(string algorithmId);
    }
}
