namespace Models;

public class ProposalSequenceModel
{
    public int Year { get; private set; }
    public int LastSequence { get; private set; }
    public long Version { get; private set; }

    public ProposalSequenceModel(int year)
    {
        if (year < 1)
        {
            throw new ArgumentException("Ano inválido.");
        }

        Year = year;
        LastSequence = 0;
        Version = 0;
    }

    private ProposalSequenceModel()
    {
    }

    public int Advance()
    {
        LastSequence++;
        Version++;
        return LastSequence;
    }
}
