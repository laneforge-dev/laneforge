using Laneforge.Agents.Models.PendingInputs;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static IReadOnlyList<PendingInputQuestionContract> Map(IReadOnlyList<PendingInputQuestion> questions)
    {
        if (questions.Count == 0)
        {
            return [];
        }

        var result = new List<PendingInputQuestionContract>(questions.Count);
        foreach (var question in questions)
        {
            var options = new List<PendingInputOptionContract>(question.Options.Count);
            foreach (var option in question.Options)
            {
                options.Add(new PendingInputOptionContract(option.Label, option.Description));
            }

            result.Add(new PendingInputQuestionContract(question.Question, question.Header, question.MultiSelect, options));
        }

        return result;
    }
}
