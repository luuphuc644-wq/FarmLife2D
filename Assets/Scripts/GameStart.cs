using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

public class GameStart : MonoBehaviour
{
    [SerializeField] private Tilemap groundMap;
    [SerializeField] private Sprite[] characterFrames;
    [SerializeField] private Sprite[] cowSprites;
    [SerializeField] private Sprite[] chickenSprites;
    [SerializeField] private float moveSpeed = 3f;

    private Rigidbody2D _playerBody;
    private SpriteRenderer _playerRenderer;
    private Camera _mainCamera;
    private GameObject _mapObject;
    private AudioSource _footstepSource;
    private AudioClip _ambientClip;
    private AudioClip _footstepClip;
    private FarmGameManager _gameManager;
    private FarmMobileUI _mobileUI;
    private Vector2 _moveDirection;
    private float _stepTimer;
    private int _facingRow;

    private void Start()
    {
        if (Application.isMobilePlatform)
        {
            Screen.orientation = ScreenOrientation.LandscapeLeft;
        }

        if (groundMap == null)
        {
            Debug.LogError("FarmScene cần gán Ground Tilemap cho GameStart.");
            return;
        }

        if (characterFrames == null || characterFrames.Length < 16)
        {
            Debug.LogError("Hãy gán đủ 16 sprite nhân vật cho GameStart.characterFrames.");
            return;
        }

        if (cowSprites == null || cowSprites.Length == 0 ||
            chickenSprites == null || chickenSprites.Length == 0)
        {
            Debug.LogError("Hãy gán sprite bò và gà để tạo vật nuôi trong nông trại.");
            return;
        }

        groundMap.gameObject.SetActive(false);
        _mapObject = new GameObject("Farm Map");
        FarmMapBuilder mapBuilder = _mapObject.AddComponent<FarmMapBuilder>();
        Vector3 spawnPosition = mapBuilder.Build(cowSprites, chickenSprites);
        CreatePlayer(spawnPosition);
        StartAmbientSound();
        _gameManager = gameObject.AddComponent<FarmGameManager>();
        _gameManager.Initialize(_playerBody.transform, characterFrames);
        _mobileUI = gameObject.AddComponent<FarmMobileUI>();
        _mobileUI.Initialize(_gameManager);
        _gameManager.SetUI(_mobileUI);

        _mainCamera = Camera.main;
        if (_mainCamera == null)
        {
            Debug.LogError("FarmScene cần một camera đang bật với tag MainCamera.");
            return;
        }

        _mainCamera.orthographicSize =
            Mathf.Max(FarmMapBuilder.MapHeight * 0.56f,
                FarmMapBuilder.MapWidth / (2f * _mainCamera.aspect) + 1f);
        _mainCamera.transform.position = new Vector3(0f, 0f, _mainCamera.transform.position.z);
    }

    private void Update()
    {
        if (_playerBody == null)
        {
            return;
        }

        _moveDirection = ReadMoveInput();
        HandleGameplayInput();
        if (_moveDirection.sqrMagnitude > 0.01f)
        {
            if (Mathf.Abs(_moveDirection.x) > Mathf.Abs(_moveDirection.y))
            {
                _facingRow = _moveDirection.x < 0f ? 1 : 2;
            }
            else
            {
                _facingRow = _moveDirection.y > 0f ? 3 : 0;
            }

            int walkFrame = Mathf.FloorToInt(Time.time * 10f) % 4;
            _playerRenderer.sprite = characterFrames[_facingRow * 4 + walkFrame];
            PlayFootsteps();
        }
        else
        {
            _playerRenderer.sprite = characterFrames[_facingRow * 4];
            _stepTimer = 0f;
        }
    }

    private void FixedUpdate()
    {
        if (_playerBody != null)
        {
            Vector2 nextPosition =
                _playerBody.position + _moveDirection * moveSpeed * Time.fixedDeltaTime;
            nextPosition.x = Mathf.Clamp(nextPosition.x,
                -FarmMapBuilder.MapWidth / 2f + 0.5f, FarmMapBuilder.MapWidth / 2f - 0.5f);
            nextPosition.y = Mathf.Clamp(nextPosition.y,
                -FarmMapBuilder.MapHeight / 2f + 0.5f, FarmMapBuilder.MapHeight / 2f - 0.5f);
            _playerBody.MovePosition(nextPosition);
        }
    }

    private void LateUpdate()
    {
        if (_mainCamera == null || _playerBody == null)
        {
            return;
        }

        Vector3 target = _playerBody.transform.position;
        target.z = _mainCamera.transform.position.z;
        float follow = 1f - Mathf.Exp(-8f * Time.deltaTime);
        _mainCamera.transform.position =
            Vector3.Lerp(_mainCamera.transform.position, target, follow);
        float targetSize = Mathf.Max(FarmMapBuilder.MapHeight * 0.56f,
            FarmMapBuilder.MapWidth / (2f * _mainCamera.aspect) + 1f);
        if (Mathf.Abs(_mainCamera.orthographicSize - targetSize) > 0.05f)
        {
            _mainCamera.orthographicSize = targetSize;
        }
    }

    private void CreatePlayer(Vector3 spawnPosition)
    {
        GameObject player = new GameObject("Player");
        player.transform.position = spawnPosition;

        GameObject visual = new GameObject("Character Sprite");
        visual.transform.SetParent(player.transform, false);
        visual.transform.localPosition = new Vector3(-0.5f, -0.56f, 0f);

        _playerRenderer = visual.AddComponent<SpriteRenderer>();
        _playerRenderer.sprite = characterFrames[0];
        _playerRenderer.sortingOrder = 2;

        _playerBody = player.AddComponent<Rigidbody2D>();
        _playerBody.gravityScale = 0f;
        _playerBody.freezeRotation = true;
        _playerBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        BoxCollider2D collider = player.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(0.5f, 0.45f);
        collider.offset = new Vector2(0f, -0.28f);

        _footstepSource = player.AddComponent<AudioSource>();
        _footstepSource.playOnAwake = false;
        _footstepSource.spatialBlend = 0f;
        _footstepSource.volume = 0.65f;

        _footstepClip = CreateFootstepClip();
    }

    private void StartAmbientSound()
    {
        _ambientClip = CreateAmbientClip();
        AudioSource ambientSource = gameObject.AddComponent<AudioSource>();
        ambientSource.clip = _ambientClip;
        ambientSource.loop = true;
        ambientSource.volume = 0.16f;
        ambientSource.spatialBlend = 0f;
        ambientSource.Play();
    }

    private void PlayFootsteps()
    {
        _stepTimer -= Time.deltaTime;
        if (_stepTimer <= 0f)
        {
            _footstepSource.PlayOneShot(_footstepClip);
            _stepTimer = 0.38f;
        }
    }

    private Vector2 ReadMoveInput()
    {
        Vector2 direction = Vector2.zero;
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
            {
                direction.x -= 1f;
            }

            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
            {
                direction.x += 1f;
            }

            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
            {
                direction.y -= 1f;
            }

            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
            {
                direction.y += 1f;
            }
        }

        if (Gamepad.current != null)
        {
            direction += Gamepad.current.leftStick.ReadValue();
        }

        if (_mobileUI != null)
        {
            direction += _mobileUI.MoveInput;
        }

        return Vector2.ClampMagnitude(direction, 1f);
    }

    private void HandleGameplayInput()
    {
        if (_gameManager == null || Keyboard.current == null)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard.spaceKey.wasPressedThisFrame)
        {
            _gameManager.UseSelectedTool();
        }

        if (keyboard.digit1Key.wasPressedThisFrame)
        {
            _gameManager.UseTool(FarmTool.Hoe);
        }
        else if (keyboard.digit2Key.wasPressedThisFrame)
        {
            _gameManager.UseTool(FarmTool.Plant);
        }
        else if (keyboard.digit3Key.wasPressedThisFrame)
        {
            _gameManager.UseTool(FarmTool.Water);
        }
        else if (keyboard.digit4Key.wasPressedThisFrame)
        {
            _gameManager.UseTool(FarmTool.Harvest);
        }

        if (keyboard.qKey.wasPressedThisFrame)
        {
            _gameManager.CycleSeed();
        }

        if (keyboard.eKey.wasPressedThisFrame)
        {
            _gameManager.TalkToMerchant();
        }

        if (keyboard.fKey.wasPressedThisFrame)
        {
            _gameManager.FeedAnimals();
        }

        if (keyboard.bKey.wasPressedThisFrame)
        {
            _gameManager.BuySeeds();
        }

        if (keyboard.gKey.wasPressedThisFrame)
        {
            _gameManager.BuyHay();
        }

        if (keyboard.rKey.wasPressedThisFrame)
        {
            _gameManager.SellHarvest();
        }

        if (keyboard.cKey.wasPressedThisFrame)
        {
            _gameManager.CraftFertilizer();
        }

        if (keyboard.hKey.wasPressedThisFrame)
        {
            _gameManager.Sleep();
        }

        if (keyboard.leftShiftKey.wasPressedThisFrame)
        {
            _gameManager.FertilizePlot();
        }

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            _gameManager.SaveGame();
        }
    }

    private static AudioClip CreateAmbientClip()
    {
        const int sampleRate = 22050;
        const float duration = 5f;
        int sampleCount = sampleRate * (int)duration;
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float time = (float)i / sampleRate;
            float fade = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * time / duration);
            float wind =
                Mathf.Sin(2f * Mathf.PI * 110f * time) * 0.012f +
                Mathf.Sin(2f * Mathf.PI * 163f * time) * 0.006f;
            float birds = 0f;

            birds += BirdChirp(time, 0.8f);
            birds += BirdChirp(time, 2.7f);
            birds += BirdChirp(time, 4.1f);
            samples[i] = (wind + birds) * fade;
        }

        AudioClip clip = AudioClip.Create("Farm Ambience", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static float BirdChirp(float time, float startTime)
    {
        float progress = time - startTime;
        if (progress < 0f || progress > 0.22f)
        {
            return 0f;
        }

        float envelope = Mathf.Sin(Mathf.PI * progress / 0.22f);
        float frequency = Mathf.Lerp(1900f, 1400f, progress / 0.22f);
        return Mathf.Sin(2f * Mathf.PI * frequency * progress) * envelope * 0.025f;
    }

    private static AudioClip CreateFootstepClip()
    {
        const int sampleRate = 22050;
        const float duration = 0.11f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float time = (float)i / sampleRate;
            float noise = Mathf.Sin(i * 12.9898f) * 43758.5453f;
            noise -= Mathf.Floor(noise);
            noise = noise * 2f - 1f;
            float envelope = 1f - time / duration;
            float thump = Mathf.Sin(2f * Mathf.PI * 95f * time) * 0.25f;
            samples[i] = (noise * 0.16f + thump) * envelope;
        }

        AudioClip clip = AudioClip.Create("Grass Footstep", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OnDestroy()
    {
        if (_mapObject != null)
        {
            Destroy(_mapObject);
        }

        if (_ambientClip != null)
        {
            Destroy(_ambientClip);
        }

        if (_footstepClip != null)
        {
            Destroy(_footstepClip);
        }
    }
}
