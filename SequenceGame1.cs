using System.Collections;  // we need this for coroutines
using System.Collections.Generic;  // we need this for lists
using System.Text;  // we need this for string building
using UnityEngine;  // this is the main unity stuff
using TMPro;  // we need this for the text on screen

public class SequenceGame : MonoBehaviour
{
    public enum Dir { Up, Down, Left, Right }  // these are the directions player can pick
    private enum Phase { Show, Input, GameOver }  // these are the game states

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI highScoreText;  // shows the best score
    [SerializeField] private TextMeshProUGUI scoreText;      // shows current score
    [SerializeField] private TextMeshProUGUI livesText;      // shows how many lives left
    [SerializeField] private TextMeshProUGUI timerText;      // shows time remaining
    [SerializeField] private TextMeshProUGUI sequenceText;   // shows the sequence player needs to follow
    [SerializeField] private RectTransform   sequenceBox;    // the box around sequence text

    [Header("Center Message")]
    [SerializeField] private TextMeshProUGUI gameOverCenterText;  // shows game over message

    [Header("Rules / Scoring")]
    [SerializeField] private int  maxLives = 3;           // how many mistakes player can make
    [SerializeField] private int  pointsPerRound = 100;   // points player gets for each correct round

    [Header("Sequence Growth")]
    [SerializeField] private int  startLength = 3;             // how many arrows at start
    [SerializeField] private int  lengthIncreasePerRound = 1;  // how many more arrows each round
    [SerializeField] private int  wrapEvery = 12;              // put new line after this many arrows
    [SerializeField] private int  maxSequenceLength = 14;      // stop growing after this

    [Header("Show-Time (reveal)")]
    [SerializeField] private float startShowTime = 3f;        // how long arrows show at first
    [SerializeField] private int   roundsPerDecrease = 3;     // how often to make showing time shorter
    [SerializeField] private float showTimeDecrease = 1f;     // how much to reduce showing time by
    [SerializeField] private float minShowTime = 1f;          // dont go lower than this time

    [Header("Input Window (grows each round)")]
    [SerializeField] private float baseInputWindowSeconds = 5f;   // how much time player has to input at start
    [SerializeField] private float inputIncreasePerRound  = 3f;   // how much more time player gets each round
    [SerializeField] private float maxInputWindowSeconds  = 60f;  // max time player can have to input

    [Header("Debug")]
    [SerializeField] private bool  debugUseFixedSequence = false;      // for testing with fixed pattern
    [SerializeField] private string debugFixedSequence   = "Up,Left,Right";  // the test pattern

    [Header("Rewards")]
    [SerializeField] private RewardSpawner rewardSpawner;  // makes particles when player gets it right

    [Header("Game Over FX")]
    [SerializeField] private ParticleSystem gameOverSmoke;  // smoke when game ends
    [SerializeField] private CameraShake    cameraShake;    // screen shake when game ends

    [Header("Audio")]
    [SerializeField] private AudioSource sfxSource;       // main sound player
    [SerializeField] private AudioSource inputStartSource;  // plays sound when input starts
    [SerializeField] private AudioSource correctSource;   // plays sound when player is right
    [SerializeField] private AudioSource wrongSource;     // plays sound when player is wrong
    [SerializeField] private AudioSource explosionSource;  // plays sound when game ends
    
    [SerializeField] private AudioClip sfxInputStart;    // the sound for start of input like stone in water
    [SerializeField] private AudioClip sfxCorrect;       // the ding sound when correct
    [SerializeField] private AudioClip sfxWrong;         // the buzz sound when wrong
    [SerializeField] private AudioClip sfxExplosion;     // the boom sound at game over

    // --- runtime ---
    private Phase phase = Phase.Show;                    // what game state we are in
    private readonly List<Dir> target = new List<Dir>(); // the pattern player needs to remember
    private readonly List<Dir> input  = new List<Dir>(); // what player has pressed so far

    private int round = 0;    // what round we are on
    private int lives;        // how many chances left
    private int score;        // current points
    private int highScore;    // best score ever

    private float currentShowTime;  // how long to show arrows this round
    private float showTimeLeft;     // how much time left for showing

    private float currentInputWindow;  // how long player has to input this round
    private float inputTimeLeft;       // how much time left for input

    private bool  isProcessingResult = false;     // are we checking answer right now
    private bool  gameOverTriggered = false;      // makes sure game over only happens once
    private bool  explosionPlayed = false;        // makes sure boom sound only plays once
    private System.Random rng = new System.Random();  // for making random directions

    void Start()
    {
        ValidateWiring();  // check if all things are connected right

        highScore = PlayerPrefs.GetInt("MM_HighScore", 0);  // load best score from memory
        if (highScoreText) highScoreText.text = $"High: {highScore}";  // show best score on screen
        StartGame();  // begin the game
    }

    void ValidateWiring()
    {
        if (!sfxSource) Debug.LogWarning("[SequenceGame] Main SFX AudioSource is NOT assigned.");  // warn if main sound player missing
        
        // make sound player for input start if missing
        if (!inputStartSource) {
            Debug.Log("Creating Input Start AudioSource");
            GameObject go = new GameObject("InputStartSource");  // make new object
            go.transform.parent = transform;  // put it in this object
            inputStartSource = go.AddComponent<AudioSource>();  // add sound player to it
            inputStartSource.playOnAwake = false;  // dont play sounds right away
            inputStartSource.loop = false;  // dont repeat sounds
        }
        
        // make sound player for correct answer if missing
        if (!correctSource) {
            Debug.Log("Creating Correct Sound AudioSource");
            GameObject go = new GameObject("CorrectSource");  // make new object
            go.transform.parent = transform;  // put it in this object
            correctSource = go.AddComponent<AudioSource>();  // add sound player to it
            correctSource.playOnAwake = false;  // dont play sounds right away
            correctSource.loop = false;  // dont repeat sounds
        }
        
        // make sound player for wrong answer if missing
        if (!wrongSource) {
            Debug.Log("Creating Wrong Sound AudioSource");
            GameObject go = new GameObject("WrongSource");  // make new object
            go.transform.parent = transform;  // put it in this object
            wrongSource = go.AddComponent<AudioSource>();  // add sound player to it
            wrongSource.playOnAwake = false;  // dont play sounds right away
            wrongSource.loop = false;  // dont repeat sounds
        }
        
        // make sound player for explosion if missing
        if (!explosionSource) {
            Debug.Log("Creating Explosion Sound AudioSource");
            GameObject go = new GameObject("ExplosionSource");  // make new object
            go.transform.parent = transform;  // put it in this object
            explosionSource = go.AddComponent<AudioSource>();  // add sound player to it
            explosionSource.playOnAwake = false;  // dont play sounds right away
            explosionSource.loop = false;  // dont repeat sounds
        }

        // check if all text is connected right
        if (!scoreText)     Debug.LogError("[SequenceGame] ScoreText not assigned.");  // need score text
        if (!livesText)     Debug.LogError("[SequenceGame] LivesText not assigned.");  // need lives text
        if (!timerText)     Debug.LogError("[SequenceGame] TimerText not assigned.");  // need timer text
        if (!sequenceText)  Debug.LogError("[SequenceGame] SequenceText not assigned.");  // need sequence text
        if (!sequenceBox)   Debug.LogError("[SequenceGame] SequenceBox not assigned.");  // need box for sequence
    }

    void StartGame()
    {
        round = 0;                     // start at first round
        score = 0;                     // start with no points
        lives = maxLives;              // start with full lives
        isProcessingResult = false;    // not checking answer yet
        gameOverTriggered = false;     // game not over yet
        explosionPlayed = false;       // explosion not played yet
        
        // stop all sounds playing
        if (sfxSource) sfxSource.Stop();                  // stop main sounds
        if (inputStartSource) inputStartSource.Stop();    // stop input sound
        if (correctSource) correctSource.Stop();          // stop correct sound
        if (wrongSource) wrongSource.Stop();              // stop wrong sound
        if (explosionSource) explosionSource.Stop();      // stop explosion sound

        if (gameOverCenterText) gameOverCenterText.gameObject.SetActive(false);  // hide game over text
        if (gameOverSmoke) gameOverSmoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);  // stop smoke

        UpdateHUD();      // update all text on screen
        target.Clear();   // clear old pattern
        input.Clear();    // clear old inputs

        NextRound();      // start first round
    }

    void UpdateHUD()
    {
        if (scoreText) scoreText.text = $"Score: {score}";  // show current score on screen
        if (livesText) livesText.text = $"Lives: {lives}";  // show lives left on screen
    }

    void NextRound()
    {
        round++;  // increase round counter

        int len = Mathf.Min(maxSequenceLength, startLength + (round - 1) * lengthIncreasePerRound);  // figure out how long sequence should be
        int decreases = (round - 1) / Mathf.Max(1, roundsPerDecrease);  // figure out how much to reduce show time
        currentShowTime = Mathf.Max(minShowTime, startShowTime - decreases * showTimeDecrease);  // calculate show time but not below minimum

        currentInputWindow = Mathf.Min(
            maxInputWindowSeconds,  // dont go above max
            baseInputWindowSeconds + (round - 1) * inputIncreasePerRound  // give more time each round
        );

        GenerateSequence(len);  // make new sequence to remember
        input.Clear();  // clear old inputs

        EnterShowPhase();  // start showing sequence
    }

    void EnterShowPhase()
    {
        phase = Phase.Show;  // change to show phase
        showTimeLeft = currentShowTime;  // reset the timer

        if (sequenceBox) sequenceBox.gameObject.SetActive(true);  // make box visible
        if (sequenceText) sequenceText.text = FormatWrapped(target, wrapEvery);  // show the sequence
        if (timerText) timerText.text = $"{showTimeLeft:0.0}s";  // update timer text

        if (sequenceBox) StartCoroutine(PopIn(sequenceBox, 0.12f, 0.82f, 1f));  // animate box popping in
    }

    void EnterInputPhase()
    {
        phase = Phase.Input;  // change to input phase
        inputTimeLeft = currentInputWindow;  // reset the timer

        PlayInputStartSound();  // play sound to tell player to start

        if (sequenceBox) sequenceBox.gameObject.SetActive(true);  // make box visible
        if (sequenceText) sequenceText.text = "";  // clear sequence so player has to remember
        if (timerText) timerText.text = $"{inputTimeLeft:0.0}s";  // update timer text
    }

    void Update()
    {
        // keys for testing sounds
        if (Input.GetKeyDown(KeyCode.Alpha1)) PlayInputStartSound();  // press 1 to test start sound
        if (Input.GetKeyDown(KeyCode.Alpha2)) PlayCorrectSound();     // press 2 to test correct sound
        if (Input.GetKeyDown(KeyCode.Alpha3)) PlayWrongSound();       // press 3 to test wrong sound
        if (Input.GetKeyDown(KeyCode.Alpha4)) PlayExplosionSound();   // press 4 to test explosion

        if (phase == Phase.GameOver)
        {
            if (Input.GetKeyDown(KeyCode.R)) StartGame();  // press R to restart when game over
            return;  // dont do anything else if game over
        }

        if (phase == Phase.Show)
        {
            showTimeLeft -= Time.deltaTime;  // count down the timer
            if (timerText) timerText.text = $"{Mathf.Max(0f, showTimeLeft):0.0}s";  // update timer text never below 0
            if (showTimeLeft <= 0f) EnterInputPhase();  // when timer runs out start input phase
            return;  // dont do anything else during show phase
        }

        if (phase == Phase.Input && !isProcessingResult)
        {
            inputTimeLeft -= Time.deltaTime;  // count down the timer
            if (timerText) timerText.text = $"{Mathf.Max(0f, inputTimeLeft):0.0}s";  // update timer text never below 0

            // check for arrow keys or WASD
            if (Input.GetKeyDown(KeyCode.UpArrow)    || Input.GetKeyDown(KeyCode.W)) AddInput(Dir.Up);     // up arrow
            if (Input.GetKeyDown(KeyCode.DownArrow)  || Input.GetKeyDown(KeyCode.S)) AddInput(Dir.Down);   // down arrow
            if (Input.GetKeyDown(KeyCode.LeftArrow)  || Input.GetKeyDown(KeyCode.A)) AddInput(Dir.Left);   // left arrow
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) AddInput(Dir.Right);  // right arrow

            // show what player has input so far
            if (sequenceText) sequenceText.text = $"<size=80%><color=#FFFF00>Input: {FormatWrapped(input, wrapEvery)}</color></size>";

            // if player presses space
            if (Input.GetKeyDown(KeyCode.Space))
            {
                if (input.Count == target.Count) { Confirm(); return; }  // check answer if inputs match target length
                else
                {
                    // tell player to finish sequence
                    if (sequenceText) sequenceText.text =
                        $"<size=80%><color=#FF6666>Finish the sequence!</color></size>\n<size=80%><color=#FFFF00>Input: {FormatWrapped(input, wrapEvery)}</color></size>";
                    return;
                }
            }

            // auto check if all inputs entered
            if (input.Count == target.Count && target.Count > 0) { Confirm(); return; }
            // auto check if time runs out
            if (inputTimeLeft <= 0f) { Confirm(); }
        }
    }

    void AddInput(Dir d)
    {
        if (input.Count >= target.Count) return;
        input.Add(d);
    }

    void Confirm()
    {
        if (isProcessingResult) return;  // dont check twice
        isProcessingResult = true;  // mark that we are checking

        bool match = (input.Count == target.Count);  // first check if counts match
        if (match)
        {
            for (int i = 0; i < target.Count; i++)
                if (target[i] != input[i]) { match = false; break; }  // check each direction
        }

        if (sequenceBox) sequenceBox.gameObject.SetActive(true);  // show the box

        if (match)
        {
            if (sequenceText) sequenceText.text = "<size=100%><color=#00FF00>CORRECT!</color></size>";  // show correct
            PlayCorrectSound();  // play happy sound
        }
        else
        {
            if (sequenceText) sequenceText.text = "<size=100%><color=#FF0000>INCORRECT!</color></size>";  // show wrong
            PlayWrongSound();  // play sad sound
        }

        Debug.Log($"[Confirm] round={round}, match={match}, lives={lives}, score={score}");  // log for debugging
        StartCoroutine(ShowResultAndContinue(match));  // wait then continue
    }

    IEnumerator ShowResultAndContinue(bool wasCorrect)
    {
        // wait a bit for sound to finish
        yield return new WaitForSeconds(0.9f);

        if (wasCorrect)
        {
            score += pointsPerRound;  // add points for getting it right
            if (scoreText) scoreText.text = $"Score: {score}";  // update score on screen

            if (score > highScore)
            {
                highScore = score;  // update high score
                PlayerPrefs.SetInt("MM_HighScore", highScore);  // save high score to memory
                if (highScoreText) highScoreText.text = $"High: {highScore}";  // update high score on screen
            }

            if (rewardSpawner) rewardSpawner.Burst();  // make celebration particles

            isProcessingResult = false;  // done checking
            NextRound();  // go to next round
        }
        else
        {
            int before = lives;
            lives = Mathf.Max(0, lives - 1);  // lose a life but not below 0
            if (livesText) livesText.text = $"Lives: {lives}";  // update lives on screen
            Debug.Log($"[Result] wrong -> lives {before} -> {lives}");  // log for debugging

            isProcessingResult = false;  // done checking

            if (lives <= 0 && !gameOverTriggered) {
                GameOver();  // game over when no lives left
            }
            else {
                NextRound();  // try again with next round
            }
        }
    }

    void GameOver()
    {
        // make sure we only do game over once
        if (gameOverTriggered) {
            Debug.LogWarning("GameOver already triggered!");
            return;
        }
        
        // mark game as over
        gameOverTriggered = true;
        
        // change to game over state
        phase = Phase.GameOver;
        
        // stop all sounds
        if (sfxSource) sfxSource.Stop();
        if (inputStartSource) inputStartSource.Stop();
        if (correctSource) correctSource.Stop();
        if (wrongSource) wrongSource.Stop();
        
        // play boom sound
        PlayExplosionSound();
        
        // update what shows on screen
        if (timerText)  timerText.text = "";  // clear timer
        if (sequenceBox) sequenceBox.gameObject.SetActive(true);  // show box
        if (sequenceText) sequenceText.text = "<size=85%>Press R to restart</size>";  // show restart text

        // show game over text
        if (gameOverCenterText)
        {
            gameOverCenterText.gameObject.SetActive(true);  // show game over text
            gameOverCenterText.transform.SetAsLastSibling();  // make sure text is on top
        }

        // show smoke effect
        if (gameOverSmoke)
        {
            gameOverSmoke.gameObject.SetActive(true);  // show smoke
            gameOverSmoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);  // clear old smoke
            gameOverSmoke.Play();  // start new smoke
        }
        
        if (cameraShake) cameraShake.Play(0.8f, 0.18f);  // shake the screen
    }

    void PlaySFX(AudioClip clip, float vol = 1f)
    {
        if (!sfxSource) { Debug.LogWarning("No SFX AudioSource assigned."); return; }
        if (!clip)      { Debug.LogWarning("Null SFX clip."); return; }
        
        sfxSource.PlayOneShot(clip, vol);
    }
    
    void PlayInputStartSound()
    {
        if (!inputStartSource) {
            Debug.LogWarning("No Input Start AudioSource!");  // warn if missing sound player
            PlaySFX(sfxInputStart, 0.9f);  // try using main sound player instead
            return;
        }
        
        if (!sfxInputStart) {
            Debug.LogWarning("No Input Start sound clip!");  // warn if missing sound file
            return;
        }
        
        // make sure sound plays fresh
        inputStartSource.Stop();  // stop any current sound
        inputStartSource.clip = sfxInputStart;  // set sound to play
        inputStartSource.volume = 1.0f;  // set volume to full
        inputStartSource.Play();  // play the sound
        
        Debug.Log("Playing Input Start sound");  // log for debugging
    }
    
    void PlayCorrectSound()
    {
        if (!correctSource) {
            Debug.LogWarning("No Correct Sound AudioSource!");  // warn if missing sound player
            PlaySFX(sfxCorrect, 1.0f);  // try using main sound player instead
            return;
        }
        
        if (!sfxCorrect) {
            Debug.LogWarning("No Correct sound clip!");  // warn if missing sound file
            return;
        }
        
        // make sure sound plays fresh
        correctSource.Stop();  // stop any current sound
        correctSource.clip = sfxCorrect;  // set sound to play
        correctSource.volume = 1.0f;  // set volume to full
        correctSource.Play();  // play the sound
        
        Debug.Log("Playing Correct sound");  // log for debugging
    }
    
    void PlayWrongSound()
    {
        if (!wrongSource) {
            Debug.LogWarning("No Wrong Sound AudioSource!");  // warn if missing sound player
            PlaySFX(sfxWrong, 1.0f);  // try using main sound player instead
            return;
        }
        
        if (!sfxWrong) {
            Debug.LogWarning("No Wrong sound clip!");  // warn if missing sound file
            return;
        }
        
        // make sure sound plays fresh
        wrongSource.Stop();  // stop any current sound
        wrongSource.clip = sfxWrong;  // set sound to play
        wrongSource.volume = 1.0f;  // set volume to full
        wrongSource.Play();  // play the sound
        
        Debug.Log("Playing Wrong sound");  // log for debugging
    }
    
    void PlayExplosionSound()
    {
        // make sure explosion only plays once
        if (explosionPlayed) {
            Debug.LogWarning("Explosion already played. Ignoring.");
            return;
        }
        
        // only play during game over
        if (phase != Phase.GameOver) {
            Debug.LogWarning("PlayExplosionSound() called outside GameOver; ignoring.");
            return;
        }
        
        if (!explosionSource) {
            Debug.LogWarning("No Explosion AudioSource!");  // warn if missing sound player
            if (sfxSource && sfxExplosion) {
                sfxSource.PlayOneShot(sfxExplosion, 1.5f);  // try using main sound player
            }
            explosionPlayed = true;  // mark as played
            return;
        }
        
        if (!sfxExplosion) {
            Debug.LogWarning("No Explosion sound clip!");  // warn if missing sound file
            return;
        }
        
        // make sure sound plays properly
        explosionSource.Stop();  // stop any current sound
        explosionSource.clip = sfxExplosion;  // set sound to play
        explosionSource.volume = 1.5f;  // make it louder than normal
        explosionSource.spatialBlend = 0f;  // make it play same volume everywhere
        explosionSource.priority = 0;  // make sure it plays over other sounds
        explosionSource.Play();  // play the sound
        
        // try playing on main player too just to be sure
        if (sfxSource && sfxSource != explosionSource) {
            sfxSource.PlayOneShot(sfxExplosion, 1.0f);
        }
        
        explosionPlayed = true;  // mark as played
        Debug.Log("Playing Explosion sound (Game Over)");  // log for debugging
    }

    void GenerateSequence(int len)
    {
        target.Clear();  // clear old sequence

        if (debugUseFixedSequence)  // if using test pattern
        {
            var parts = debugFixedSequence.Split(',');  // split up the test pattern
            foreach (var p in parts)
            {
                var s = p.Trim().ToLowerInvariant();  // clean up each part
                if      (s == "up")    target.Add(Dir.Up);      // add up to sequence
                else if (s == "down")  target.Add(Dir.Down);    // add down to sequence
                else if (s == "left")  target.Add(Dir.Left);    // add left to sequence
                else if (s == "right") target.Add(Dir.Right);   // add right to sequence
            }
        }
        else  // make random sequence
        {
            if (len > 64) len = 64;  // dont make too long
            for (int i = 0; i < len; i++) target.Add((Dir)rng.Next(0, 4));  // add random directions
        }
    }

    IEnumerator PopIn(RectTransform rt, float dur, float from, float to)
    {
        float t = 0f;  // time counter
        rt.localScale = Vector3.one * from;  // start size
        while (t < dur)  // loop until done
        {
            t += Time.deltaTime;  // increase time
            float k = Mathf.SmoothStep(0f, 1f, t / dur);  // smooth animation curve
            float s = Mathf.Lerp(from, to, k);  // calculate current size
            rt.localScale = new Vector3(s, s, 1f);  // set new size
            yield return null;  // wait for next frame
        }
        rt.localScale = Vector3.one * to;  // make sure we end at exact size
    }

    string FormatWrapped(List<Dir> list, int wrapEveryN)
    {
        if (list == null || list.Count == 0) return "";  // return empty if no directions
        var sb = new StringBuilder();  // make string builder for speed
        for (int i = 0; i < list.Count; i++)  // go through each direction
        {
            if (i > 0)  // after first one
            {
                if (wrapEveryN > 0 && (i % wrapEveryN == 0)) sb.Append('\n');  // add new line every N arrows
                else sb.Append(' ');  // add space between arrows
            }
            sb.Append(Symbol(list[i]));  // add arrow symbol
        }
        return sb.ToString();  // return the final string
    }

    string Symbol(Dir d)
    {
        switch (d)
        {
            case Dir.Up:    return "↑";  // up arrow symbol
            case Dir.Down:  return "↓";  // down arrow symbol
            case Dir.Left:  return "←";  // left arrow symbol
            case Dir.Right: return "→";  // right arrow symbol
        }
        return "?";  // fallback if something weird happens
    }
} 
