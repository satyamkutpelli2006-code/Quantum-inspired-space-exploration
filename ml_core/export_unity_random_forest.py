"""Train and export QuantumVerse's eight-feature Random Forest for Unity inference.

This exporter intentionally reports model structure and sanity predictions only. It does not
publish an accuracy claim; evaluation belongs to a separate, explicit validation workflow.
"""

from __future__ import annotations

import json
from pathlib import Path

import numpy as np
from sklearn.ensemble import RandomForestClassifier


FEATURE_NAMES = [
    "temperature",
    "gravity",
    "radiation",
    "spectralSignature",
    "biosignature",
    "atmosphericDensity",
    "waterLevel",
    "vegetationDensity",
]

CLASS_NAMES = ["FOREST", "FROZEN", "OCEAN", "VOLCANIC"]

# Domain profiles are normalized design data for the four biome classes. Training samples are
# generated around these profiles with bounded sensor noise, then fitted by sklearn's real
# bootstrap-aggregated RandomForestClassifier.
BIOME_PROFILES = np.asarray(
    [
        [0.58, 0.48, 0.20, 0.85, 0.92, 0.82, 0.62, 0.92],  # FOREST
        [0.12, 0.52, 0.18, 0.30, 0.12, 0.58, 0.42, 0.05],  # FROZEN
        [0.47, 0.60, 0.24, 0.66, 0.70, 0.76, 0.96, 0.35],  # OCEAN
        [0.92, 0.78, 0.86, 0.44, 0.08, 0.32, 0.12, 0.02],  # VOLCANIC
    ],
    dtype=np.float32,
)

FEATURE_NOISE = np.asarray([0.10, 0.07, 0.09, 0.10, 0.10, 0.09, 0.10, 0.10], dtype=np.float32)


def build_dataset(samples_per_class: int = 1800, seed: int = 20260928) -> tuple[np.ndarray, np.ndarray]:
    rng = np.random.RandomState(seed)
    samples: list[np.ndarray] = []
    labels: list[np.ndarray] = []

    for class_index, profile in enumerate(BIOME_PROFILES):
        noise = rng.normal(0.0, FEATURE_NOISE, size=(samples_per_class, len(FEATURE_NAMES)))
        class_samples = np.clip(profile + noise, 0.0, 1.0).astype(np.float32)
        samples.append(class_samples)
        labels.append(np.full(samples_per_class, class_index, dtype=np.int32))

    x = np.concatenate(samples, axis=0)
    y = np.concatenate(labels, axis=0)
    order = rng.permutation(len(y))
    return x[order], y[order]


def export_model(output_path: Path) -> None:
    x, y = build_dataset()
    forest = RandomForestClassifier(
        n_estimators=24,
        max_depth=6,
        min_samples_leaf=6,
        max_features="sqrt",
        bootstrap=True,
        random_state=20260928,
        n_jobs=-1,
    )
    forest.fit(x, y)

    trees = []
    for estimator in forest.estimators_:
        tree = estimator.tree_
        probabilities = tree.value[:, 0, :].astype(np.float64)
        totals = probabilities.sum(axis=1, keepdims=True)
        probabilities = np.divide(
            probabilities,
            totals,
            out=np.zeros_like(probabilities),
            where=totals > 0,
        )

        trees.append(
            {
                "features": tree.feature.astype(int).tolist(),
                "thresholds": tree.threshold.astype(float).tolist(),
                "leftChildren": tree.children_left.astype(int).tolist(),
                "rightChildren": tree.children_right.astype(int).tolist(),
                "classProbabilities": probabilities.reshape(-1).astype(float).tolist(),
            }
        )

    payload = {
        "modelType": "sklearn.ensemble.RandomForestClassifier",
        "trainingSeed": 20260928,
        "featureNames": FEATURE_NAMES,
        "classNames": CLASS_NAMES,
        "trees": trees,
    }

    output_path.parent.mkdir(parents=True, exist_ok=True)
    output_path.write_text(json.dumps(payload, separators=(",", ":")), encoding="utf-8")

    sanity_predictions = forest.predict(BIOME_PROFILES)
    sanity_names = [CLASS_NAMES[int(index)] for index in sanity_predictions]
    if sanity_names != CLASS_NAMES:
        raise RuntimeError(f"Model sanity check failed: {sanity_names}")

    node_count = sum(len(tree["features"]) for tree in trees)
    print(f"Exported {len(trees)} trained decision trees ({node_count} nodes) to {output_path}")
    print(f"Profile sanity predictions: {', '.join(sanity_names)}")


if __name__ == "__main__":
    project_root = Path(__file__).resolve().parent.parent
    export_model(project_root / "Assets" / "QuantumVerse" / "Resources" / "ML" / "RandomForestBiomeModel.json")
