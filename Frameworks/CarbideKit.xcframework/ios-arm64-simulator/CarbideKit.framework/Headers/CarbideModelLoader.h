//
//  CarbideModelLoader.h
//  CarbideKit
//
//  Copyright © 2026 Two Lives Left. All rights reserved.
//

#import <Foundation/Foundation.h>
#import <SceneKit/SceneKit.h>

NS_ASSUME_NONNULL_BEGIN

/// Reads models as mesh.read does, for showing outside a running project
@interface CarbideModelLoader : NSObject

/// The model at rest, with its colors and textures but not its cameras, lights or animations.
/// Needs no runtime, so it can be called on any thread. Nil if the file can't be read.
+ (nullable SCNScene *)sceneWithContentsOfURL:(NSURL *)url;

- (instancetype)init NS_UNAVAILABLE;

@end

NS_ASSUME_NONNULL_END
