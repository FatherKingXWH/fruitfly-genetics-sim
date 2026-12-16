using System.Collections.Generic;

public class QuizControl
{
    private static QuizControl instance;
    public static QuizControl Instance
    {
        get
        {
            if (instance == null)
            {
                instance = new QuizControl();
            }

            return instance;
        }
    }

    private List<int> RightAnswer = new List<int>();

    public void SetAnswer(int answer)
    {
        RightAnswer.Clear();
        RightAnswer.Add(answer);
    }

    public void SetAnswer(List<int> answers)
    {
        RightAnswer = answers;
    }

    public bool CheckAnswer(int answer)
    {
        if (RightAnswer.Count == 1)
        {
            if (RightAnswer[0] == answer)
            {
                return true;
            }
            else
            {
                return false;
            }
        }
        else
        {
            return false;
        }
    }

    public bool CheckAnswer(List<int> answers)
    {
        RightAnswer.Sort();
        answers.Sort();
        int count = RightAnswer.Count;
        if (answers.Count == count)
        {
            for (int i = 0; i < count; i++)
            {
                if (answers[i] != RightAnswer[i])
                {
                    return false;
                }
            }
            return true;
        }
        return false;
    }
}
